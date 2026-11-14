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
