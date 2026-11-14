using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class TournamentSuspensionIntegrationTests
{
    private const int OrganizerId = 2;
    private const string Reason = "Falla técnica en el servidor";

    [TestMethod]
    public async Task OwnerSuspendsTournamentThroughPatchAndSeesTheReason()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournamentInProgress(factory);
        Authenticate(factory, client, Role.Organizer, OrganizerId);

        using var response = await client.PatchAsJsonAsync(TournamentUrl(tournament), new { status = "Suspended", reason = Reason });

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Suspended", result.GetProperty("status").GetString());
        Assert.AreEqual(Reason, result.GetProperty("suspensionReason").GetString());
        Assert.AreEqual(TournamentStatus.Suspended, tournament.Status);
    }

    [TestMethod]
    public async Task AnonymousFindsSuspendedTournamentWithItsReasonInTheList()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournamentInProgress(factory);
        tournament.Suspend(Reason);

        using var response = await client.GetAsync("/api/v1/tournaments?status=Suspended");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var result = (await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().Single();
        Assert.AreEqual(tournament.Id, result.GetProperty("id").GetInt32());
        Assert.AreEqual("Suspended", result.GetProperty("status").GetString());
        Assert.AreEqual(Reason, result.GetProperty("suspensionReason").GetString());
    }

    [TestMethod]
    public async Task AnonymousSeesTheSuspensionReasonInTheDetail()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournamentInProgress(factory);
        tournament.Suspend(Reason);

        using var response = await client.GetAsync(TournamentUrl(tournament));

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Suspended", result.GetProperty("status").GetString());
        Assert.AreEqual(Reason, result.GetProperty("suspensionReason").GetString());
    }

    [TestMethod]
    public async Task SuspensionIsAuditedWithItsReason()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournamentInProgress(factory);
        Authenticate(factory, client, Role.Organizer, OrganizerId);

        using var response = await client.PatchAsJsonAsync(TournamentUrl(tournament), new { status = "Suspended", reason = Reason });

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var log = scope.ServiceProvider.GetRequiredService<IAuditLogRepository>().GetById(1);
        Assert.IsNotNull(log);
        Assert.AreEqual(OrganizerId, log.ResponsibleUserId);
        Assert.AreEqual($"Se cambió el estado del torneo: En curso → Suspendido. Motivo: {Reason}.", log.Description);
    }

    [TestMethod]
    public async Task OwnerResumesTournamentAndTheReasonDisappears()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournamentInProgress(factory);
        tournament.Suspend(Reason);
        Authenticate(factory, client, Role.Organizer, OrganizerId);

        using var response = await client.PatchAsJsonAsync(TournamentUrl(tournament), new { status = "InProgress" });

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("InProgress", result.GetProperty("status").GetString());
        Assert.IsFalse(result.TryGetProperty("suspensionReason", out _));
    }

    [TestMethod]
    public async Task AdministratorCancelsSuspendedTournament()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournamentInProgress(factory);
        tournament.Suspend(Reason);
        Authenticate(factory, client, Role.Administrator, 1);

        using var response = await client.PatchAsJsonAsync(TournamentUrl(tournament), new { status = "Cancelled" });

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(TournamentStatus.Cancelled, tournament.Status);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.IsFalse(result.TryGetProperty("suspensionReason", out _));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("Falla")]
    public async Task InvalidReasonReturnsBadRequest(string? reason)
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournamentInProgress(factory);
        Authenticate(factory, client, Role.Organizer, OrganizerId);

        using var response = await client.PatchAsJsonAsync(TournamentUrl(tournament), new { status = "Suspended", reason });

        await AssertError(response, HttpStatusCode.BadRequest, "Validation");
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
    }

    [TestMethod]
    public async Task OpenTournamentCannotBeSuspended()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournamentInProgress(factory);
        tournament.Status = TournamentStatus.Open;
        Authenticate(factory, client, Role.Organizer, OrganizerId);

        using var response = await client.PatchAsJsonAsync(TournamentUrl(tournament), new { status = "Suspended", reason = Reason });

        await AssertError(response, HttpStatusCode.Conflict, "TournamentNotInProgress");
    }

    [TestMethod]
    public async Task TournamentInProgressCannotBeResumed()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournamentInProgress(factory);
        Authenticate(factory, client, Role.Organizer, OrganizerId);

        using var response = await client.PatchAsJsonAsync(TournamentUrl(tournament), new { status = "InProgress" });

        await AssertError(response, HttpStatusCode.Conflict, "TournamentNotSuspended");
    }

    [TestMethod]
    public async Task ForeignOrganizerCannotSuspendTournament()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournamentInProgress(factory);
        Authenticate(factory, client, Role.Organizer, 99);

        using var response = await client.PatchAsJsonAsync(TournamentUrl(tournament), new { status = "Suspended", reason = Reason });

        await AssertError(response, HttpStatusCode.Forbidden, "NotTournamentOrganizer");
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
    }

    [TestMethod]
    public async Task PlayerCannotSuspendTournament()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournamentInProgress(factory);
        Authenticate(factory, client, Role.Player, 10);

        using var response = await client.PatchAsJsonAsync(TournamentUrl(tournament), new { status = "Suspended", reason = Reason });

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
    }

    [TestMethod]
    public async Task NumericStatusOutsideTheEnumReturnsBadRequest()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournamentInProgress(factory);
        Authenticate(factory, client, Role.Organizer, OrganizerId);

        using var response = await client.PatchAsJsonAsync(TournamentUrl(tournament), new { status = 999 });

        await AssertError(response, HttpStatusCode.BadRequest, "Validation");
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
    }

    private static async Task AssertError(HttpResponseMessage response, HttpStatusCode status, string error)
    {
        Assert.AreEqual(status, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(error, body.GetProperty("error").GetString());
        Assert.IsFalse(string.IsNullOrWhiteSpace(body.GetProperty("message").GetString()));
    }

    private static HttpClient CreateClient(InMemoryApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static string TournamentUrl(Tournament tournament) => $"/api/v1/tournaments/{tournament.Id}";

    private static User UserFor(int id, Role role) =>
        new($"Name{id}", $"Last{id}", $"user{id}@farmeort.uy", $"user{id}", "PlayerPassword#123", new DateTime(2000, 1, 1), role)
        { Id = id };

    private static Tournament SeedTournamentInProgress(InMemoryApiFactory factory)
    {
        var tournament = new Tournament
        {
            Name = "Torneo suspendible",
            Code = "SUSP2026",
            Description = "Torneo En curso para probar la suspensión",
            EloRuleId = 1,
            EloRule = factory.Services.GetRequiredService<IEloRuleRepository>().GetById(1)!,
            OrganizerId = OrganizerId,
            Capacity = 4,
            Status = TournamentStatus.InProgress,
        };
        factory.Services.GetRequiredService<ITournamentRepository>().Add(tournament);
        return tournament;
    }

    private static void Authenticate(InMemoryApiFactory factory, HttpClient client, Role role, int id)
    {
        var token = Guid.NewGuid().ToString();
        factory.Services.GetRequiredService<ISessionRepository>().Add(new Session(token, UserFor(id, role)));
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", token);
    }
}