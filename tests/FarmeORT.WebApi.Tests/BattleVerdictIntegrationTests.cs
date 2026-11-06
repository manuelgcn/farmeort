using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class BattleVerdictIntegrationTests
{
    private const int OrganizerId = 2;
    private const int StarterId = 10;
    private const int RivalId = 11;
    private const string Comment = "El rival abandonó la batalla.";

    [TestMethod]
    public async Task OrganizerResolvesAbandonedBattleUpdatingEloAndEliminatingTheLoser()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var battle = SeedBattle(factory);
        Authenticate(factory, client, Role.Organizer, OrganizerId);

        using var response = await client.PostAsJsonAsync(VerdictUrl(battle.Id), new { winnerId = RivalId, comment = Comment });

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var verdict = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Finished", verdict.GetProperty("status").GetString());
        Assert.AreEqual(Comment, verdict.GetProperty("verdictComment").GetString());
        var winner = verdict.GetProperty("participants").EnumerateArray()
            .Single(participant => participant.GetProperty("isWinner").GetBoolean());
        Assert.AreEqual(RivalId, winner.GetProperty("playerId").GetInt32());
        Assert.AreEqual(User.InitialElo, winner.GetProperty("eloBefore").GetInt32());
        Assert.AreEqual(1216, winner.GetProperty("eloAfter").GetInt32());
        Assert.AreEqual(1184, battle.Participants[0].Registration.Player.Elo);
        Assert.AreEqual(RegistrationStatus.Eliminated, battle.Participants[0].Registration.Status);
    }

    [TestMethod]
    [DataRow(null, OrganizerId, RivalId, Comment, false, HttpStatusCode.Unauthorized, "Unauthorized")]
    [DataRow(Role.Player, StarterId, StarterId, Comment, false, HttpStatusCode.Forbidden, "Forbidden")]
    [DataRow(Role.Organizer, 3, RivalId, Comment, false, HttpStatusCode.Forbidden, "NotTournamentOrganizer")]
    [DataRow(Role.Organizer, OrganizerId, RivalId, Comment, true, HttpStatusCode.NotFound, "BattleNotFound")]
    [DataRow(Role.Organizer, OrganizerId, 12, Comment, false, HttpStatusCode.Conflict, "WinnerNotAParticipant")]
    [DataRow(Role.Organizer, OrganizerId, RivalId, "123456789", false, HttpStatusCode.BadRequest, "Validation")]
    public async Task RejectedVerdictReturnsErrorBodyAndLeavesBattlePending(Role? role, int actorId, int winnerId,
        string comment, bool missingBattle, HttpStatusCode expectedStatus, string expectedError)
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var battle = SeedBattle(factory);
        if (role.HasValue)
        {
            Authenticate(factory, client, role.Value, actorId);
        }

        using var response = await client.PostAsJsonAsync(
            VerdictUrl(missingBattle ? 99 : battle.Id), new { winnerId, comment });

        Assert.AreEqual(expectedStatus, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(expectedError, error.GetProperty("error").GetString());
        Assert.IsFalse(string.IsNullOrWhiteSpace(error.GetProperty("message").GetString()));
        Assert.AreEqual(BattleStatus.Pending, battle.Status);
        Assert.AreEqual(User.InitialElo, battle.Participants[0].Registration.Player.Elo);
    }

    [TestMethod]
    public async Task SecondVerdictIsRejectedAsNotResolvable()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var battle = SeedBattle(factory);
        Authenticate(factory, client, Role.Organizer, OrganizerId);
        using var first = await client.PostAsJsonAsync(VerdictUrl(battle.Id), new { winnerId = RivalId, comment = Comment });

        using var second = await client.PostAsJsonAsync(VerdictUrl(battle.Id), new { winnerId = StarterId, comment = Comment });

        Assert.AreEqual(HttpStatusCode.Conflict, second.StatusCode);
        var error = await second.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("BattleNotResolvable", error.GetProperty("error").GetString());
        Assert.AreEqual(RivalId, battle.Winner!.Registration.Player.Id);
    }

    private static HttpClient CreateClient(InMemoryApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static string VerdictUrl(int battleId) => $"/api/v1/battles/{battleId}/verdict";

    private static User UserFor(int id, Role role) =>
        new("Pedro", "Perez", $"user{id}@farmeort.uy", $"user{id}", "PepePassword#12345",
            new DateTime(2000, 1, 1), role)
        { Id = id };

    // Torneo del organizador 2, En curso, con una batalla Pendiente entre 10 y 11 (fallarla es un abandono).
    private static Battle SeedBattle(InMemoryApiFactory factory)
    {
        var tournament = new Tournament { EloRuleId = 1, EloRule = factory.Services.GetRequiredService<IEloRuleRepository>().GetById(1)!, OrganizerId = OrganizerId, Capacity = 4 };
        foreach (var id in Enumerable.Range(StarterId, 4))
        {
            tournament.Registrations.Add(new Registration(UserFor(id, Role.Player)));
        }

        var battle = new Battle(tournament.Registrations[0], tournament.Registrations[1], firstPlaysFirst: true);
        tournament.Start([battle]);
        factory.Services.GetRequiredService<ITournamentRepository>().Add(tournament);

        return battle;
    }

    private static void Authenticate(InMemoryApiFactory factory, HttpClient client, Role role, int id)
    {
        var token = Guid.NewGuid().ToString();
        factory.Services.GetRequiredService<ISessionRepository>().Add(new Session(token, UserFor(id, role)));
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", token);
    }
}