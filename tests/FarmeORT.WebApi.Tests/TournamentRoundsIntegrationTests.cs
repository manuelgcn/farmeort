using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class TournamentRoundsIntegrationTests
{
    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    public async Task FewerThanTwoSurvivorsReturnsExplicitConflict(int survivorCount)
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournament(factory);
        var battle = new Battle(tournament.Registrations[0], tournament.Registrations[1], true);
        typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(battle, BattleStatus.Finished);
        var previous = tournament.Start([battle]);
        foreach (var registration in tournament.Registrations.Skip(survivorCount))
        {
            registration.Eliminate();
        }
        Authenticate(factory, client, Role.Organizer);

        using var response = await client.PostAsync(RoundsUrl(tournament), null);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("NotEnoughRoundParticipants", error.GetProperty("error").GetString());
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        Assert.AreSame(previous, tournament.GetRounds().Single());
        Assert.IsNull(tournament.ChampionId);
        using var scope = factory.Services.CreateScope();
        Assert.IsNull(scope.ServiceProvider.GetRequiredService<IAuditLogRepository>().GetById(1));
    }

    [TestMethod]
    public async Task RoundsQueryRejectsInvalidAuthorizationHeader()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournament(factory);
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", "invalid");

        using var response = await client.GetAsync(RoundsUrl(tournament));

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Unauthorized", error.GetProperty("error").GetString());
    }


    [TestMethod]
    [DataRow(Role.Player, 2, 1, "Cancelled", HttpStatusCode.Forbidden, "Forbidden")]
    [DataRow(Role.Player, 2, 1, "Finished", HttpStatusCode.Forbidden, "Forbidden")]
    [DataRow(null, 2, 1, "Finished", HttpStatusCode.Unauthorized, "Unauthorized")]
    [DataRow(Role.Organizer, 99, 1, "Finished", HttpStatusCode.Forbidden, "NotTournamentOrganizer")]
    [DataRow(Role.Organizer, 2, 99, "Finished", HttpStatusCode.NotFound, "TournamentNotFound")]
    [DataRow(Role.Organizer, 2, 1, "Finished", HttpStatusCode.Conflict, "TournamentRoundsMissing")]
    [DataRow(Role.Organizer, 2, 1, "Open", HttpStatusCode.BadRequest, "Validation")]
    [DataRow(Role.Organizer, 2, 1, "InProgress", HttpStatusCode.Conflict, "TournamentNotSuspended")]
    [DataRow(Role.Administrator, 2, 1, "InProgress", HttpStatusCode.Forbidden, "Forbidden")]
    public async Task PatchPreservesTransitionAuthorizationAndErrors(Role? role, int actorId, int requestedId,
        string status, HttpStatusCode expectedStatus, string expectedError)
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournament(factory);
        tournament.Status = TournamentStatus.InProgress;
        if (role.HasValue)
        {
            Authenticate(factory, client, role.Value, actorId);
        }

        using var response = await client.PatchAsJsonAsync($"/api/v1/tournaments/{requestedId}", new { status });

        Assert.AreEqual(expectedStatus, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(expectedError, error.GetProperty("error").GetString());
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        Assert.IsNull(tournament.ChampionId);
    }


    [TestMethod]
    public async Task GetRoundsOfMissingTournamentReturnsNotFound()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);

        using var response = await client.GetAsync("/api/v1/tournaments/99/rounds");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("TournamentNotFound", error.GetProperty("error").GetString());
    }


    [TestMethod]
    [DataRow(null, 2, 1, true, HttpStatusCode.Unauthorized, "Unauthorized")]
    [DataRow(Role.Player, 2, 1, true, HttpStatusCode.Forbidden, "Forbidden")]
    [DataRow(Role.Administrator, 2, 1, true, HttpStatusCode.Forbidden, "Forbidden")]
    [DataRow(Role.Organizer, 99, 1, true, HttpStatusCode.Forbidden, "NotTournamentOrganizer")]
    [DataRow(Role.Organizer, 2, 99, true, HttpStatusCode.NotFound, "TournamentNotFound")]
    [DataRow(Role.Organizer, 2, 1, false, HttpStatusCode.Conflict, "TournamentCapacityNotFilled")]
    public async Task PostRoundsPreservesHttpErrors(Role? role, int actorId, int requestedId, bool full,
        HttpStatusCode expectedStatus, string expectedError)
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournament(factory);
        if (!full)
        {
            tournament.Registrations.RemoveAt(0);
        }
        if (role.HasValue)
        {
            Authenticate(factory, client, role.Value, actorId);
        }

        using var response = await client.PostAsync($"/api/v1/tournaments/{requestedId}/rounds", null);

        Assert.AreEqual(expectedStatus, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual((int)expectedStatus, error.GetProperty("status").GetInt32());
        Assert.AreEqual(expectedError, error.GetProperty("error").GetString());
        Assert.IsFalse(string.IsNullOrWhiteSpace(error.GetProperty("message").GetString()));
        Assert.AreEqual(JsonValueKind.Array, error.GetProperty("details").ValueKind);
        Assert.AreEqual(TournamentStatus.Open, tournament.Status);
        Assert.IsEmpty(tournament.GetRounds());
        using var scope = factory.Services.CreateScope();
        Assert.IsNull(scope.ServiceProvider.GetRequiredService<IAuditLogRepository>().GetById(1));
    }


    [TestMethod]
    public async Task AdministratorCannotFinishEvenWithMatchingOrganizerId()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournament(factory);
        tournament.Status = TournamentStatus.InProgress;
        foreach (var registration in tournament.Registrations.Skip(1))
        {
            registration.Eliminate();
        }
        Authenticate(factory, client, Role.Administrator);

        using var response = await client.PatchAsJsonAsync($"/api/v1/tournaments/{tournament.Id}", new { status = "Finished" });

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        Assert.IsNull(tournament.ChampionId);
    }


    [TestMethod]
    public async Task OrganizerCannotCancelTournament()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournament(factory);
        Authenticate(factory, client, Role.Organizer);

        using var response = await client.PatchAsJsonAsync($"/api/v1/tournaments/{tournament.Id}", new { status = "Cancelled" });

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.AreEqual(TournamentStatus.Open, tournament.Status);
        Assert.IsTrue(tournament.Registrations.All(r => r.Status == RegistrationStatus.Accepted));
    }


    [TestMethod]
    public async Task OwnerFinishesTournamentThroughPatchAndReceivesChampion()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournament(factory);
        tournament.Status = TournamentStatus.InProgress;
        foreach (var registration in tournament.Registrations.Skip(1))
        {
            registration.Eliminate();
        }
        Authenticate(factory, client, Role.Organizer);

        using var response = await client.PatchAsJsonAsync($"/api/v1/tournaments/{tournament.Id}", new { status = "Finished" });

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Finished", result.GetProperty("status").GetString());
        Assert.AreEqual(10, result.GetProperty("champion").GetProperty("id").GetInt32());
        Assert.AreEqual("user10", result.GetProperty("champion").GetProperty("nickname").GetString());
        Assert.AreEqual(10, tournament.ChampionId);
        AssertSingleAudit(factory, tournament.Id, "En curso → Finalizado");
    }


    [TestMethod]
    public async Task TournamentDetailIncludesSameRoundRepresentation()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournament(factory);
        tournament.AddRound([new Battle(tournament.Registrations[0], tournament.Registrations[1], true)]);

        using var detailResponse = await client.GetAsync($"/api/v1/tournaments/{tournament.Id}");
        using var roundsResponse = await client.GetAsync(RoundsUrl(tournament));

        Assert.AreEqual(HttpStatusCode.OK, detailResponse.StatusCode);
        var detail = await detailResponse.Content.ReadFromJsonAsync<JsonElement>();
        var rounds = await roundsResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(rounds.GetRawText(), detail.GetProperty("rounds").GetRawText());
    }


    [TestMethod]
    public async Task AnyoneCanReadTypedRounds()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournament(factory);
        tournament.AddRound([new Battle(tournament.Registrations[0], tournament.Registrations[1], true)]);

        using var response = await client.GetAsync(RoundsUrl(tournament));

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var rounds = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(1, rounds.GetArrayLength());
        Assert.AreEqual(1, rounds[0].GetProperty("number").GetInt32());
        Assert.AreEqual(10, rounds[0].GetProperty("battles")[0].GetProperty("participants")[0].GetProperty("playerId").GetInt32());
    }


    [TestMethod]
    public async Task OwnerCreatesRoundWithBattlesAndParticipants()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournament(factory);
        Authenticate(factory, client, Role.Organizer);

        using var response = await client.PostAsync(RoundsUrl(tournament), null);

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        var round = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreNotEqual(0, round.GetProperty("id").GetInt32());
        Assert.IsTrue(round.GetProperty("battles").EnumerateArray().All(b => b.GetProperty("id").GetInt32() != 0));
        using var getResponse = await client.GetAsync(RoundsUrl(tournament));
        Assert.AreEqual(HttpStatusCode.OK, getResponse.StatusCode);
        var savedRounds = await getResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(round.GetRawText(), savedRounds[0].GetRawText());
        Assert.AreEqual(1, round.GetProperty("number").GetInt32());
        Assert.AreEqual(2, round.GetProperty("battles").GetArrayLength());
        var battle = round.GetProperty("battles")[0];
        Assert.AreEqual("Pending", battle.GetProperty("status").GetString());
        Assert.AreEqual(2, battle.GetProperty("participants").GetArrayLength());
        var participant = battle.GetProperty("participants")[0];
        Assert.IsGreaterThan(0, participant.GetProperty("playerId").GetInt32());
        Assert.IsNotNull(participant.GetProperty("nickname").GetString());
        Assert.AreEqual(1000, participant.GetProperty("eloBefore").GetInt32());
        Assert.AreEqual(1, battle.GetProperty("participants").EnumerateArray()
            .Count(p => p.GetProperty("playsFirst").GetBoolean()));
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        AssertSingleAudit(factory, tournament.Id, "Abierto → En curso");
    }

    private static void AssertSingleAudit(InMemoryApiFactory factory, int tournamentId, string transition)
    {
        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IAuditLogRepository>();
        var log = repository.GetById(1);
        Assert.IsNotNull(log);
        Assert.AreEqual(tournamentId, log.EntityId);
        Assert.AreEqual(2, log.ResponsibleUserId);
        Assert.AreEqual($"Se cambió el estado del torneo: {transition}.", log.Description);
        Assert.IsNull(repository.GetById(2));
    }

    private static HttpClient CreateClient(InMemoryApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static string RoundsUrl(Tournament tournament) => $"/api/v1/tournaments/{tournament.Id}/rounds";

    private static User UserFor(int id, Role role) =>
        new("Pedro", "Perez", $"user{id}@farmeort.uy", $"user{id}", "PepePassword#12345",
            new DateTime(2000, 1, 1), role)
        { Id = id, Elo = 1000 };

    private static Tournament SeedTournament(InMemoryApiFactory factory)
    {
        var tournament = new Tournament { EloRuleId = 1, EloRule = factory.Services.GetRequiredService<IEloRuleRepository>().GetById(1)!, OrganizerId = 2, Capacity = 4 };
        tournament.Registrations.AddRange(Enumerable.Range(10, 4).Select(id => new Registration(UserFor(id, Role.Player))));
        factory.Services.GetRequiredService<ITournamentRepository>().Add(tournament);
        return tournament;
    }

    private static void Authenticate(InMemoryApiFactory factory, HttpClient client, Role role, int id = 2)
    {
        var token = Guid.NewGuid().ToString();
        factory.Services.GetRequiredService<ISessionRepository>().Add(new Session(token, UserFor(id, role)));
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", token);
    }
}