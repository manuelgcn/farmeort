using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class BattleTurnsIntegrationTests
{
    private const int StarterId = 10;
    private const int RivalId = 11;
    private const int OutsiderId = 12;
    private const int SkillId = 5;

    [TestMethod]
    public async Task StarterCastsDeclaredSkillAndTurnPassesToRival()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var battle = SeedBattle(factory);
        Authenticate(factory, client, Role.Player, StarterId);

        using var response = await client.PostAsJsonAsync(TurnsUrl(battle.Id), new { skillId = SkillId });

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        var turn = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(1, turn.GetProperty("turnNumber").GetInt32());
        Assert.AreEqual(StarterId, turn.GetProperty("playerId").GetInt32());
        Assert.AreEqual(SkillId, turn.GetProperty("skillId").GetInt32());
        Assert.AreEqual("Pending", turn.GetProperty("battleStatus").GetString());
        Assert.AreEqual(RivalId, turn.GetProperty("nextPlayerId").GetInt32());
        Assert.HasCount(1, battle.Turns);
    }

    [TestMethod]
    [DataRow(null, StarterId, false, HttpStatusCode.Unauthorized, "Unauthorized")]
    [DataRow(Role.Organizer, 2, false, HttpStatusCode.Forbidden, "Forbidden")]
    [DataRow(Role.Administrator, 1, false, HttpStatusCode.Forbidden, "Forbidden")]
    [DataRow(Role.Player, OutsiderId, false, HttpStatusCode.Forbidden, "NotBattleParticipant")]
    [DataRow(Role.Player, RivalId, false, HttpStatusCode.Conflict, "NotYourTurn")]
    [DataRow(Role.Player, StarterId, true, HttpStatusCode.NotFound, "BattleNotFound")]
    public async Task RejectedCastReturnsErrorBodyAndLeavesBattleUnchanged(Role? role, int actorId, bool missingBattle,
        HttpStatusCode expectedStatus, string expectedError)
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var battle = SeedBattle(factory);
        if (role.HasValue)
        {
            Authenticate(factory, client, role.Value, actorId);
        }

        using var response = await client.PostAsJsonAsync(
            TurnsUrl(missingBattle ? 99 : battle.Id), new { skillId = SkillId });

        Assert.AreEqual(expectedStatus, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual((int)expectedStatus, error.GetProperty("status").GetInt32());
        Assert.AreEqual(expectedError, error.GetProperty("error").GetString());
        Assert.IsFalse(string.IsNullOrWhiteSpace(error.GetProperty("message").GetString()));
        Assert.IsEmpty(battle.Turns);
        Assert.AreEqual(BattleStatus.Pending, battle.Status);
    }

    private static HttpClient CreateClient(InMemoryApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static string TurnsUrl(int battleId) => $"/api/v1/battles/{battleId}/turns";

    private static User UserFor(int id, Role role) =>
        new("Pedro", "Perez", $"user{id}@farmeort.uy", $"user{id}", "PepePassword#12345",
            new DateTime(2000, 1, 1), role)
        { Id = id };

    // Torneo En curso con una batalla Pendiente entre 10 (empieza) y 11; 12 es un jugador ajeno.
    // Los tres declararon la skill para que el único motivo de rechazo sea el que se prueba.
    private static Battle SeedBattle(InMemoryApiFactory factory)
    {
        var tournament = new Tournament { EloRuleId = 1, EloRule = factory.Services.GetRequiredService<IEloRuleRepository>().GetById(1)!, OrganizerId = 2, Capacity = 4 };
        var playerSkills = factory.Services.GetRequiredService<IPlayerSkillRepository>();
        foreach (var id in Enumerable.Range(StarterId, 4))
        {
            var player = UserFor(id, Role.Player);
            tournament.Registrations.Add(new Registration(player));
            playerSkills.Add(new PlayerSkill(player, new Skill { Id = SkillId }, 3, new DateOnly(2026, 1, 1)));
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