using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class BattleSuspensionIntegrationTests
{
    private const int OrganizerId = 2;
    private const int StarterId = 10;
    private const int RivalId = 11;
    private const int SkillId = 5;
    private const string Reason = "Falla técnica en el servidor";
    private const string Comment = "El rival abandonó la batalla.";

    [TestMethod]
    public async Task CastingInSuspendedTournamentReturnsConflictAndKeepsBattlePending()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedBattle(factory, out var battle);
        tournament.Suspend(Reason);
        Authenticate(factory, client, Role.Player, StarterId);

        using var response = await client.PostAsJsonAsync(TurnsUrl(battle.Id), new { skillId = SkillId });

        var message = await AssertError(response, HttpStatusCode.Conflict, "TournamentSuspended");
        StringAssert.Contains(message, Reason);
        Assert.IsEmpty(battle.Turns);
        Assert.AreEqual(BattleStatus.Pending, battle.Status);
    }

    [TestMethod]
    public async Task ResolvingInSuspendedTournamentReturnsConflictWithoutApplyingElo()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedBattle(factory, out var battle);
        tournament.Suspend(Reason);
        Authenticate(factory, client, Role.Organizer, OrganizerId);

        using var response = await client.PostAsJsonAsync(VerdictUrl(battle.Id), new { winnerId = RivalId, comment = Comment });

        var message = await AssertError(response, HttpStatusCode.Conflict, "TournamentSuspended");
        StringAssert.Contains(message, Reason);
        Assert.AreEqual(BattleStatus.Pending, battle.Status);
        Assert.IsNull(battle.Winner);
        Assert.AreEqual(User.InitialElo, battle.Participants[0].Registration.Player.Elo);
        Assert.AreEqual(User.InitialElo, battle.Participants[1].Registration.Player.Elo);
        Assert.AreEqual(RegistrationStatus.Accepted, battle.Participants[0].Registration.Status);
    }

    [TestMethod]
    public async Task SuspendingAndResumingKeepsTheBattleTurnsAndAllowsTheNextTurn()
    {
        using var factory = new InMemoryApiFactory();
        using var playerClient = CreateClient(factory);
        using var organizerClient = CreateClient(factory);
        using var rivalClient = CreateClient(factory);
        var tournament = SeedBattle(factory, out var battle);
        Authenticate(factory, playerClient, Role.Player, StarterId);
        Authenticate(factory, organizerClient, Role.Organizer, OrganizerId);
        Authenticate(factory, rivalClient, Role.Player, RivalId);

        using var firstTurn = await playerClient.PostAsJsonAsync(TurnsUrl(battle.Id), new { skillId = SkillId });
        using var suspended = await organizerClient.PatchAsJsonAsync(TournamentUrl(tournament),
            new { status = "Suspended", reason = Reason });

        Assert.AreEqual(HttpStatusCode.Created, firstTurn.StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, suspended.StatusCode);
        Assert.AreEqual(TournamentStatus.Suspended, tournament.Status);
        Assert.HasCount(1, battle.Turns);

        using var resumed = await organizerClient.PatchAsJsonAsync(TournamentUrl(tournament),
            new { status = "InProgress" });

        Assert.AreEqual(HttpStatusCode.OK, resumed.StatusCode);
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        Assert.HasCount(1, battle.Turns);
        Assert.AreEqual(BattleStatus.Pending, battle.Status);

        using var secondTurn = await rivalClient.PostAsJsonAsync(TurnsUrl(battle.Id), new { skillId = SkillId });

        Assert.AreEqual(HttpStatusCode.Created, secondTurn.StatusCode);
        Assert.HasCount(2, battle.Turns);
    }

    private static async Task<string> AssertError(HttpResponseMessage response, HttpStatusCode status, string error)
    {
        Assert.AreEqual(status, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(error, body.GetProperty("error").GetString());
        var message = body.GetProperty("message").GetString();
        Assert.IsFalse(string.IsNullOrWhiteSpace(message));
        return message!;
    }

    private static HttpClient CreateClient(InMemoryApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static string TurnsUrl(int battleId) => $"/api/v1/battles/{battleId}/turns";

    private static string VerdictUrl(int battleId) => $"/api/v1/battles/{battleId}/verdict";

    private static string TournamentUrl(Tournament tournament) => $"/api/v1/tournaments/{tournament.Id}";

    private static User UserFor(int id, Role role) =>
        new("Pedro", "Perez", $"user{id}@farmeort.uy", $"user{id}", "PepePassword#12345",
            new DateTime(2000, 1, 1), role)
        { Id = id };

    // Torneo En curso con una batalla Pendiente entre 10 (empieza) y 11.
    private static Tournament SeedBattle(InMemoryApiFactory factory, out Battle battle)
    {
        var tournament = new Tournament
        {
            EloRuleId = 1,
            EloRule = factory.Services.GetRequiredService<IEloRuleRepository>().GetById(1)!,
            OrganizerId = OrganizerId,
            Capacity = 4,
        };
        var playerSkills = factory.Services.GetRequiredService<IPlayerSkillRepository>();
        foreach (var id in Enumerable.Range(StarterId, 4))
        {
            var player = UserFor(id, Role.Player);
            tournament.Registrations.Add(new Registration(player));
            playerSkills.Add(new PlayerSkill(player, new Skill { Id = SkillId }, 3, new DateOnly(2026, 1, 1)));
        }

        battle = new Battle(tournament.Registrations[0], tournament.Registrations[1], firstPlaysFirst: true);
        tournament.Start([battle]);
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
