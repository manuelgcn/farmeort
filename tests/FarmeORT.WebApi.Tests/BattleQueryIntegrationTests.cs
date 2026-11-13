using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class BattleQueryIntegrationTests
{
    private const int OrganizerId = 2;
    private const int StarterId = 10;
    private const int RivalId = 11;
    private const int OutsiderId = 20;

    [TestMethod]
    public async Task MyTurnQueryDoesNotCacheEvenAnEmptyList()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        Authenticate(factory, client, Role.Player, RivalId);

        using var response = await client.GetAsync("/api/v1/players/me/battles");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsNotNull(response.Headers.CacheControl);
        Assert.IsTrue(response.Headers.CacheControl.NoStore);
        Assert.IsTrue(response.Headers.CacheControl.NoCache);
        Assert.IsTrue(response.Headers.Pragma.Any(value => value.Name == "no-cache"));
        Assert.AreEqual("[]", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task MyTurnFalseIsRejectedWithValidation()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        Authenticate(factory, client, Role.Player, RivalId);

        using var response = await client.GetAsync("/api/v1/players/me/battles?myTurn=false");

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Validation", error.GetProperty("error").GetString());
    }

    [TestMethod]
    public async Task PlayerListsTheirTurnBattlesAcrossTwoTournaments()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var (firstTournament, firstBattle) = SeedTournament(factory);
        var (secondTournament, secondBattle) = SeedTournament(factory);
        Authenticate(factory, client, Role.Player, RivalId);

        using var response = await client.GetAsync("/api/v1/players/me/battles?myTurn=true");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var battles = (await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToArray();
        CollectionAssert.AreEqual(new[] { firstBattle.Id, secondBattle.Id },
            battles.Select(battle => battle.GetProperty("id").GetInt32()).ToArray());
        CollectionAssert.AreEqual(new[] { firstTournament.Id, secondTournament.Id },
            battles.Select(battle => battle.GetProperty("tournamentId").GetInt32()).ToArray());
    }

    [TestMethod]
    public async Task PlayerListsEveryBattleOfTheirTournament()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var (tournament, _) = SeedTournament(factory);
        Authenticate(factory, client, Role.Player, StarterId);

        using var response = await client.GetAsync($"/api/v1/battles?tournamentId={tournament.Id}&round=1");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var battles = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(2, battles.GetArrayLength());
    }

    [TestMethod]
    public async Task ParticipantSeesTheDetailWithTheTurnSequence()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var (tournament, battle) = SeedTournament(factory);
        Authenticate(factory, client, Role.Player, RivalId);

        using var response = await client.GetAsync($"/api/v1/battles/{battle.Id}");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var detail = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(tournament.Id, detail.GetProperty("tournamentId").GetInt32());
        Assert.AreEqual(1, detail.GetProperty("round").GetInt32());
        Assert.AreEqual("Pending", detail.GetProperty("status").GetString());
        var turn = detail.GetProperty("turns").EnumerateArray().Single();
        Assert.AreEqual(StarterId, turn.GetProperty("playerId").GetInt32());
        Assert.AreEqual("AURA01", turn.GetProperty("skill").GetProperty("code").GetString());
        Assert.AreEqual(battle.Turns[0].CastAt, turn.GetProperty("castAt").GetDateTime());
    }

    [TestMethod]
    [DataRow(null, OrganizerId, "/api/v1/battles?tournamentId={0}", HttpStatusCode.Unauthorized, "Unauthorized")]
    [DataRow(Role.Administrator, 1, "/api/v1/battles", HttpStatusCode.BadRequest, "Validation")]
    [DataRow(Role.Administrator, 1, "/api/v1/battles?tournamentId=99", HttpStatusCode.NotFound, "TournamentNotFound")]
    [DataRow(Role.Organizer, 3, "/api/v1/battles?tournamentId={0}", HttpStatusCode.Forbidden, "NotTournamentOrganizer")]
    [DataRow(Role.Organizer, 3, "/api/v1/battles/{1}", HttpStatusCode.Forbidden, "NotTournamentOrganizer")]
    [DataRow(Role.Player, OutsiderId, "/api/v1/battles?tournamentId={0}", HttpStatusCode.Forbidden, "NotBattleParticipant")]
    [DataRow(Role.Player, OutsiderId, "/api/v1/battles/{1}", HttpStatusCode.Forbidden, "NotBattleParticipant")]
    [DataRow(Role.Administrator, 1, "/api/v1/battles/99", HttpStatusCode.NotFound, "BattleNotFound")]
    public async Task RejectedQueryReturnsErrorBody(Role? role, int actorId, string urlFormat,
        HttpStatusCode expectedStatus, string expectedError)
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var (tournament, battle) = SeedTournament(factory);
        if (role.HasValue)
        {
            Authenticate(factory, client, role.Value, actorId);
        }

        using var response = await client.GetAsync(string.Format(urlFormat, tournament.Id, battle.Id));

        Assert.AreEqual(expectedStatus, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(expectedError, error.GetProperty("error").GetString());
        Assert.IsFalse(string.IsNullOrWhiteSpace(error.GetProperty("message").GetString()));
    }

    private static HttpClient CreateClient(InMemoryApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static User UserFor(int id, Role role) =>
        new("Pedro", "Perez", $"user{id}@farmeort.uy", $"user{id}", "PepePassword#12345",
            new DateTime(2000, 1, 1), role)
        { Id = id };

    // Torneo del organizador 2, En curso: 10 vs 11 (con un turno lanzado por 10) y 12 vs 13.
    private static (Tournament Tournament, Battle Battle) SeedTournament(InMemoryApiFactory factory)
    {
        var tournament = new Tournament { EloRuleId = 1, EloRule = factory.Services.GetRequiredService<IEloRuleRepository>().GetById(1)!, OrganizerId = OrganizerId, Capacity = 4 };
        foreach (var id in Enumerable.Range(StarterId, 4))
        {
            tournament.Registrations.Add(new Registration(UserFor(id, Role.Player)));
        }

        var battle = new Battle(tournament.Registrations[0], tournament.Registrations[1], firstPlaysFirst: true);
        var skill = new Skill { Id = 1, Code = "AURA01", Name = "Aura farming" };
        battle.Cast(StarterId, skill.Id, [skill], []);
        tournament.Start([battle, new Battle(tournament.Registrations[2], tournament.Registrations[3], firstPlaysFirst: true)]);
        factory.Services.GetRequiredService<ITournamentRepository>().Add(tournament);

        return (tournament, battle);
    }

    private static void Authenticate(InMemoryApiFactory factory, HttpClient client, Role role, int id)
    {
        var token = Guid.NewGuid().ToString();
        factory.Services.GetRequiredService<ISessionRepository>().Add(new Session(token, UserFor(id, role)));
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", token);
    }
}
