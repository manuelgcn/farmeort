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
    [DataRow("rounds", Role.Player)]
    [DataRow("rounds", Role.Organizer)]
    [DataRow("rounds", Role.Administrator)]
    [DataRow("mandatory-skills", Role.Player)]
    [DataRow("mandatory-skills", Role.Organizer)]
    [DataRow("mandatory-skills", Role.Administrator)]
    public async Task AnyAuthenticatedRoleCanReadCancelledSubresources(string resource, Role role)
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournament(factory, TournamentStatus.Cancelled);
        Authenticate(factory, client, role);

        await AssertMatchesParent(client, tournament, resource);
    }

    [TestMethod]
    [DataRow("rounds", TournamentStatus.Open)]
    [DataRow("rounds", TournamentStatus.InProgress)]
    [DataRow("rounds", TournamentStatus.Finished)]
    [DataRow("rounds", TournamentStatus.Cancelled)]
    [DataRow("mandatory-skills", TournamentStatus.Open)]
    [DataRow("mandatory-skills", TournamentStatus.InProgress)]
    [DataRow("mandatory-skills", TournamentStatus.Finished)]
    [DataRow("mandatory-skills", TournamentStatus.Cancelled)]
    public async Task InvalidTokenIsRejectedInEveryState(string resource, TournamentStatus status)
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournament(factory, status);
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", "invalid-token");

        using var response = await client.GetAsync($"/api/v1/tournaments/{tournament.Id}/{resource}");

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Unauthorized", error.GetProperty("error").GetString());
        Assert.AreEqual(401, error.GetProperty("status").GetInt32());
        Assert.IsFalse(string.IsNullOrWhiteSpace(error.GetProperty("message").GetString()));
        Assert.AreEqual(JsonValueKind.Array, error.GetProperty("details").ValueKind);
    }

    [TestMethod]
    [DataRow("rounds", TournamentStatus.Open)]
    [DataRow("rounds", TournamentStatus.InProgress)]
    [DataRow("rounds", TournamentStatus.Finished)]
    [DataRow("mandatory-skills", TournamentStatus.Open)]
    [DataRow("mandatory-skills", TournamentStatus.InProgress)]
    [DataRow("mandatory-skills", TournamentStatus.Finished)]
    public async Task OtherStatesPreserveParentPayloadForAnonymousAndEveryRole(string resource, TournamentStatus status)
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var tournament = SeedTournament(factory, status);

        await AssertMatchesParent(client, tournament, resource);
        foreach (var role in Enum.GetValues<Role>())
        {
            Authenticate(factory, client, role);
            await AssertMatchesParent(client, tournament, resource);
        }
    }

    [TestMethod]
    [DataRow("rounds", null)]
    [DataRow("rounds", "valid")]
    [DataRow("rounds", "invalid")]
    [DataRow("mandatory-skills", null)]
    [DataRow("mandatory-skills", "valid")]
    [DataRow("mandatory-skills", "invalid")]
    public async Task MissingTournamentPreservesNotFoundAndAuthenticationPrecedence(string resource, string? token)
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        if (token == "valid")
        {
            Authenticate(factory, client, Role.Player);
        }
        else if (token is not null)
        {
            client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", token);
        }

        using var response = await client.GetAsync($"/api/v1/tournaments/999/{resource}");

        Assert.AreEqual(token == "invalid" ? HttpStatusCode.Unauthorized : HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(token == "invalid" ? "Unauthorized" : "TournamentNotFound", error.GetProperty("error").GetString());
    }

    [TestMethod]
    public async Task AnonymousCannotReadRoundsOfCancelledTournament()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        var tournament = new Tournament { EloRuleId = 1, EloRule = factory.Services.GetRequiredService<IEloRuleRepository>().GetById(1)!, OrganizerId = 2 };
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
        var tournament = new Tournament { EloRuleId = 1, EloRule = factory.Services.GetRequiredService<IEloRuleRepository>().GetById(1)!, OrganizerId = 2 };
        tournament.Cancel();
        factory.Services.GetRequiredService<ITournamentRepository>().Add(tournament);

        using var response = await client.GetAsync($"/api/v1/tournaments/{tournament.Id}/mandatory-skills");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("TournamentNotFound", error.GetProperty("error").GetString());
    }

    private static HttpClient CreateClient(InMemoryApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static Tournament SeedTournament(InMemoryApiFactory factory, TournamentStatus status)
    {
        var skill = factory.Services.GetRequiredService<ISkillRepository>().Add(new Skill());
        var tournament = new Tournament { EloRuleId = 1, EloRule = factory.Services.GetRequiredService<IEloRuleRepository>().GetById(1)!, OrganizerId = 2, RequiredSkillIds = [skill.Id] };
        if (status != TournamentStatus.Open)
        {
            var first = new Registration(Player(10));
            var second = new Registration(Player(11));
            tournament.Registrations.AddRange([first, second]);
            tournament.AddRound([new Battle(first, second, true)]);
        }
        if (status == TournamentStatus.Cancelled)
        {
            tournament.Cancel();
        }
        else
        {
            tournament.Status = status;
        }

        return factory.Services.GetRequiredService<ITournamentRepository>().Add(tournament);
    }

    private static User Player(int id) => new("Juan", "Perez", $"player{id}@farmeort.local", $"Player{id}",
        "ValidPassword#123", new DateTime(2000, 1, 1), Role.Player)
    { Id = id };

    private static void Authenticate(InMemoryApiFactory factory, HttpClient client, Role role)
    {
        var viewer = Player(99);
        viewer.Role = role;
        var token = Guid.NewGuid().ToString();
        factory.Services.GetRequiredService<ISessionRepository>().Add(new Session(token, viewer));
        client.DefaultRequestHeaders.Remove("Authorization");
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", token);
    }

    private static async Task AssertMatchesParent(HttpClient client, Tournament tournament, string resource)
    {
        var url = $"/api/v1/tournaments/{tournament.Id}";
        using var parent = await client.GetAsync(url);
        using var response = await client.GetAsync($"{url}/{resource}");

        Assert.AreEqual(HttpStatusCode.OK, parent.StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsTrue(response.Headers.CacheControl?.NoStore);
        var detail = await parent.Content.ReadFromJsonAsync<JsonElement>();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(detail.GetProperty(resource == "rounds" ? "rounds" : "mandatorySkills").GetRawText(), payload.GetRawText());
        Assert.AreEqual(resource == "rounds" && tournament.Status == TournamentStatus.Open ? 0 : 1, payload.GetArrayLength());
    }
}