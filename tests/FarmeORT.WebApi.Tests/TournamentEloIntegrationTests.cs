using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class TournamentEloIntegrationTests
{
    [TestMethod]
    public async Task VerdictUsesCurrentKWithoutRecalculatingHistoryAndZeroKStillCountsResults()
    {
        using var factory = new InMemoryApiFactory();
        using var administrator = CreateClient(factory);
        await Login(administrator, "admin@farmeort.local", "AdminPassword#123");
        using var createdRule = await administrator.PostAsJsonAsync("/api/v1/elo-rules", new { name = "Dinámica", kFactor = 32 });
        Assert.AreEqual(HttpStatusCode.Created, createdRule.StatusCode);
        var rule = await createdRule.Content.ReadFromJsonAsync<JsonElement>();
        var ruleId = rule.GetProperty("id").GetInt32();
        var organizer = factory.Services.GetRequiredService<IUserRepository>().GetByEmail("organizador@farmeort.local")!;
        using var createdTournament = await administrator.PostAsJsonAsync("/api/v1/tournaments", TournamentRequest(organizer.Id, ruleId));
        Assert.AreEqual(HttpStatusCode.Created, createdTournament.StatusCode);
        var tournamentId = (await createdTournament.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        var tournament = factory.Services.GetRequiredService<ITournamentRepository>().GetById(tournamentId)!;
        var players = SeedPlayers(factory, tournament);
        using var organizerClient = CreateClient(factory);
        await Login(organizerClient, "organizador@farmeort.local", "OrganizerPassword#123");
        var firstBattle = tournament.GetRounds()[0].Battles[0];
        var secondBattle = tournament.GetRounds()[0].Battles[1];

        await ChangeK(administrator, ruleId, 64);
        var firstVerdict = await Resolve(organizerClient, firstBattle.Id, players[0].Id);

        AssertRating(firstVerdict, players[0].Id, 1200, 1232);
        AssertRating(firstVerdict, players[1].Id, 1200, 1168);
        var firstHistory = await organizerClient.GetFromJsonAsync<JsonElement>($"/api/v1/battles/{firstBattle.Id}");
        await ChangeK(administrator, ruleId, 0);
        var secondVerdict = await Resolve(organizerClient, secondBattle.Id, players[2].Id);

        AssertRating(secondVerdict, players[2].Id, 1200, 1200);
        AssertRating(secondVerdict, players[3].Id, 1200, 1200);
        var unchangedHistory = await organizerClient.GetFromJsonAsync<JsonElement>($"/api/v1/battles/{firstBattle.Id}");
        Assert.AreEqual(firstHistory.GetRawText(), unchangedHistory.GetRawText());
        var ranking = await administrator.GetFromJsonAsync<JsonElement>("/api/v1/ranking");
        var zeroKWinner = ranking.EnumerateArray().Single(entry => entry.GetProperty("nickname").GetString() == players[2].Nickname);
        var zeroKLoser = ranking.EnumerateArray().Single(entry => entry.GetProperty("nickname").GetString() == players[3].Nickname);
        Assert.AreEqual(1200, zeroKWinner.GetProperty("elo").GetInt32());
        Assert.AreEqual(1, zeroKWinner.GetProperty("battlesWon").GetInt32());
        Assert.AreEqual(0, zeroKWinner.GetProperty("battlesLost").GetInt32());
        Assert.AreEqual(1200, zeroKLoser.GetProperty("elo").GetInt32());
        Assert.AreEqual(0, zeroKLoser.GetProperty("battlesWon").GetInt32());
        Assert.AreEqual(1, zeroKLoser.GetProperty("battlesLost").GetInt32());
    }

    private static object TournamentRequest(int organizerId, int eloRuleId)
    {
        var startDate = DateOnly.FromDateTime(DateTime.Today).AddDays(7);
        return new
        {
            code = "ELO2026",
            name = "Torneo de ELO",
            description = "Torneo para probar las reglas de ELO vigentes",
            startDate,
            endDate = startDate.AddDays(2),
            capacity = 4,
            organizerId,
            eloRuleId,
        };
    }

    private static User[] SeedPlayers(InMemoryApiFactory factory, Tournament tournament)
    {
        var users = factory.Services.GetRequiredService<IUserRepository>();
        var players = Enumerable.Range(1, 4).Select(number => new User(
            "Juan", "Perez", $"elo{number}@farmeort.uy", $"eloPlayer{number}", TestCredentials.Password,
            new DateTime(2000, 1, 1), Role.Player)).ToArray();
        foreach (var player in players)
        {
            users.Add(player);
            tournament.Register(player, []);
        }

        tournament.Start([
            new Battle(tournament.Registrations[0], tournament.Registrations[1], true),
            new Battle(tournament.Registrations[2], tournament.Registrations[3], true),
        ]);
        factory.Services.GetRequiredService<ITournamentRepository>().Update(tournament);
        return players;
    }

    private static void AssertRating(JsonElement verdict, int playerId, int before, int after)
    {
        var participant = verdict.GetProperty("participants").EnumerateArray()
            .Single(entry => entry.GetProperty("playerId").GetInt32() == playerId);
        Assert.AreEqual(before, participant.GetProperty("eloBefore").GetInt32());
        Assert.AreEqual(after, participant.GetProperty("eloAfter").GetInt32());
    }

    private static async Task<JsonElement> Resolve(HttpClient client, int battleId, int winnerId)
    {
        using var response = await client.PostAsJsonAsync($"/api/v1/battles/{battleId}/verdict",
            new { winnerId, comment = "Ganó por su mejor demostración de aura." });
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task ChangeK(HttpClient administrator, int ruleId, int kFactor)
    {
        using var response = await administrator.PutAsJsonAsync($"/api/v1/elo-rules/{ruleId}", new { name = "Dinámica", kFactor });
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    private static HttpClient CreateClient(InMemoryApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static async Task Login(HttpClient client, string email, string password)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/sessions", new { email, password });
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var session = await response.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", session.GetProperty("token").GetString());
    }
}
