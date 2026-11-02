using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class TournamentSubresourceVisibilityIntegrationTests
{
    [TestMethod]
    public async Task AnonymousCannotReadRoundsOfCancelledTournament()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        var tournament = new Tournament { OrganizerId = 2 };
        tournament.Cancel();
        factory.Services.GetRequiredService<ITournamentRepository>().Add(tournament);

        using var response = await client.GetAsync($"/api/v1/tournaments/{tournament.Id}/rounds");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("TournamentNotFound", error.GetProperty("error").GetString());
    }

    [TestMethod]
    public async Task AnonymousCannotReadMandatorySkillsOfCancelledTournament()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        var tournament = new Tournament { OrganizerId = 2 };
        tournament.Cancel();
        factory.Services.GetRequiredService<ITournamentRepository>().Add(tournament);

        using var response = await client.GetAsync($"/api/v1/tournaments/{tournament.Id}/mandatory-skills");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("TournamentNotFound", error.GetProperty("error").GetString());
    }
}
