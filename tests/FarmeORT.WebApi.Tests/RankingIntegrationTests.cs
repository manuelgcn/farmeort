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
