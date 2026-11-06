using System.Net;
using System.Net.Http.Json;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;
using FarmeORT.Models.Ranking;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class RankingIntegrationTests
{
    [TestMethod]
    public async Task AnonymousRankingResolvesProductionServicesAndReturnsPlayerStatistics()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var player = SeedUser(factory, "player1");

        using var response = await client.GetAsync("/api/v1/ranking");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var ranking = await response.Content.ReadFromJsonAsync<List<RankingResponse>>();
        Assert.IsNotNull(ranking);
        Assert.AreEqual(new RankingResponse(1, player.Nickname, player.Elo, 0, 0), ranking.Single());
    }

    [TestMethod]
    public async Task ResolvedVerdictAddsOneWinAndOneLossToAnonymousRanking()
    {
        using var factory = new InMemoryApiFactory();
        using var publicClient = CreateClient(factory);
        var organizer = SeedUser(factory, "organizer", Role.Organizer);
        var winner = SeedUser(factory, "winner");
        var loser = SeedUser(factory, "loser");
        var battle = SeedBattle(factory, organizer.Id, winner, loser);
        using var organizerClient = CreateOrganizerClient(factory, organizer);

        await ResolveBattle(organizerClient, battle.Id, winner.Id);
        using var response = await publicClient.GetAsync("/api/v1/ranking");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var ranking = await response.Content.ReadFromJsonAsync<List<RankingResponse>>();
        Assert.IsNotNull(ranking);
        CollectionAssert.AreEqual(new[]
        {
            new RankingResponse(1, winner.Nickname, winner.Elo, 1, 0),
            new RankingResponse(2, loser.Nickname, loser.Elo, 0, 1),
        }, ranking);
    }

    [TestMethod]
    public async Task TournamentMembershipFilterKeepsGlobalStatisticsFromOtherTournaments()
    {
        using var factory = new InMemoryApiFactory();
        using var publicClient = CreateClient(factory);
        var organizer = SeedUser(factory, "organizer", Role.Organizer);
        var player = SeedUser(factory, "player1");
        var rival = SeedUser(factory, "player2");
        var selectedTournament = new Tournament { EloRuleId = 1, EloRule = factory.Services.GetRequiredService<IEloRuleRepository>().GetById(1)!, OrganizerId = organizer.Id };
        selectedTournament.Registrations.Add(new Registration(player));
        factory.Services.GetRequiredService<ITournamentRepository>().Add(selectedTournament);
        var firstBattle = SeedBattle(factory, organizer.Id, player, rival);
        var secondBattle = SeedBattle(factory, organizer.Id, player, rival);
        using var organizerClient = CreateOrganizerClient(factory, organizer);

        await ResolveBattle(organizerClient, firstBattle.Id, player.Id);
        await ResolveBattle(organizerClient, secondBattle.Id, rival.Id);
        using var response = await publicClient.GetAsync($"/api/v1/ranking?tournamentId={selectedTournament.Id}");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var ranking = await response.Content.ReadFromJsonAsync<List<RankingResponse>>();
        Assert.IsNotNull(ranking);
        Assert.AreEqual(new RankingResponse(1, player.Nickname, player.Elo, 1, 1), ranking.Single());
    }

    private static async Task ResolveBattle(HttpClient client, int battleId, int winnerId)
    {
        using var verdict = await client.PostAsJsonAsync($"/api/v1/battles/{battleId}/verdict",
            new { winnerId, comment = "El rival abandono la batalla." });
        Assert.AreEqual(HttpStatusCode.OK, verdict.StatusCode);
    }

    private static Battle SeedBattle(InMemoryApiFactory factory, int organizerId, User first, User second)
    {
        var tournament = new Tournament { EloRuleId = 1, EloRule = factory.Services.GetRequiredService<IEloRuleRepository>().GetById(1)!, OrganizerId = organizerId };
        var firstRegistration = new Registration(first);
        var secondRegistration = new Registration(second);
        tournament.Registrations.AddRange([firstRegistration, secondRegistration]);
        var battle = new Battle(firstRegistration, secondRegistration, firstPlaysFirst: true);
        tournament.AddRound([battle]);
        factory.Services.GetRequiredService<ITournamentRepository>().Add(tournament);
        return battle;
    }

    private static HttpClient CreateOrganizerClient(InMemoryApiFactory factory, User organizer)
    {
        var client = CreateClient(factory);
        var token = Guid.NewGuid().ToString();
        using var scope = factory.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<ISessionRepository>().Add(new Session(token, organizer));
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", token);
        return client;
    }

    private static HttpClient CreateClient(InMemoryApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static User SeedUser(InMemoryApiFactory factory, string nickname, Role role = Role.Player)
    {
        var user = new User("Pedro", "Perez", $"{nickname}@farmeort.uy", nickname, "PepePassword#12345",
            new DateTime(2000, 1, 1), role);
        using var scope = factory.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<IUserRepository>().Add(user);
        return user;
    }
}