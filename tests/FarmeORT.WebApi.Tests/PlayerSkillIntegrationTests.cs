using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class PlayerSkillIntegrationTests
{
    private const string Route = "/api/v1/players/me/skills";
    private static readonly DateTime DeclarationDate = new(2026, 9, 1);

    [TestMethod]
    [DataRow("POST", -1, HttpStatusCode.Unauthorized)]
    [DataRow("GET", -1, HttpStatusCode.Unauthorized)]
    [DataRow("POST", (int)Role.Organizer, HttpStatusCode.Forbidden)]
    [DataRow("GET", (int)Role.Organizer, HttpStatusCode.Forbidden)]
    [DataRow("POST", (int)Role.Administrator, HttpStatusCode.Forbidden)]
    [DataRow("GET", (int)Role.Administrator, HttpStatusCode.Forbidden)]
    [DataRow("POST", (int)Role.Player, HttpStatusCode.Created)]
    [DataRow("GET", (int)Role.Player, HttpStatusCode.OK)]
    public async Task EndpointsRequireAuthenticatedPlayer(string method, int role, HttpStatusCode expected)
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = CreateClient(factory);
        var skill = AddSkill(factory);
        if (role >= 0)
        {
            await Authenticate(factory, client, (Role)role);
        }

        using var response = method == "POST"
            ? await client.PostAsJsonAsync(Route, Request(skill.Id))
            : await client.GetAsync(Route);

        Assert.AreEqual(expected, response.StatusCode);
        if (expected is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            await AssertError(response, expected, expected == HttpStatusCode.Unauthorized ? "Unauthorized" : "Forbidden");
            Assert.IsEmpty(factory.Services.GetRequiredService<IPlayerSkillRepository>().GetAllByPlayerId(2));
        }
    }

    [TestMethod]
    public async Task PostAndGetPreserveOwnDeclarationWithoutUserInternals()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var first = CreateClient(factory);
        using var second = CreateClient(factory);
        await Authenticate(factory, first, Role.Player, "First123");
        var secondPlayer = await Authenticate(factory, second, Role.Player, "Second123");
        var skill = AddSkill(factory);
        var payload = Request(skill.Id);
        payload["playerId"] = secondPlayer.Id;

        using var created = await first.PostAsJsonAsync(Route, payload);

        Assert.AreEqual(HttpStatusCode.Created, created.StatusCode);
        AssertDeclaration(await created.Content.ReadFromJsonAsync<JsonElement>(), skill.Id, 3, DeclarationDate);

        using var empty = await second.GetAsync(Route);
        Assert.AreEqual(HttpStatusCode.OK, empty.StatusCode);
        Assert.AreEqual("[]", await empty.Content.ReadAsStringAsync());

        using var otherCreated = await second.PostAsJsonAsync(Route, new { skillId = skill.Id, level = 5, declarationDate = DeclarationDate.AddDays(-1) });
        Assert.AreEqual(HttpStatusCode.Created, otherCreated.StatusCode);
        skill.Deactivate();

        using var ownList = await first.GetAsync(Route);
        Assert.AreEqual(HttpStatusCode.OK, ownList.StatusCode);
        var ownItems = await ownList.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(1, ownItems.GetArrayLength());
        AssertDeclaration(ownItems[0], skill.Id, 3, DeclarationDate);

        using var otherList = await second.GetAsync(Route);
        var otherItems = await otherList.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(1, otherItems.GetArrayLength());
        AssertDeclaration(otherItems[0], skill.Id, 5, DeclarationDate.AddDays(-1));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(6)]
    public async Task InvalidLevelReturns400WithoutPersisting(int level)
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = CreateClient(factory);
        var player = await Authenticate(factory, client);
        var payload = Request(AddSkill(factory).Id);
        payload["level"] = level;

        using var response = await client.PostAsJsonAsync(Route, payload);

        await AssertError(response, HttpStatusCode.BadRequest, "Validation");
        Assert.IsEmpty(factory.Services.GetRequiredService<IPlayerSkillRepository>().GetAllByPlayerId(player.Id));
    }

    [TestMethod]
    [DataRow("missing")]
    [DataRow("default")]
    [DataRow("null")]
    public async Task MissingOrDefaultDateReturns400WithoutPersisting(string kind)
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = CreateClient(factory);
        var player = await Authenticate(factory, client);
        var payload = Request(AddSkill(factory).Id);
        if (kind == "missing")
        {
            payload.Remove("declarationDate");
        }
        else
        {
            payload["declarationDate"] = kind == "null" ? null : default(DateTime);
        }

        using var response = await client.PostAsJsonAsync(Route, payload);

        await AssertError(response, HttpStatusCode.BadRequest, "Validation");
        Assert.IsEmpty(factory.Services.GetRequiredService<IPlayerSkillRepository>().GetAllByPlayerId(player.Id));
    }

    [TestMethod]
    public async Task MissingSkillReturns404WithoutPersisting()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = CreateClient(factory);
        var player = await Authenticate(factory, client);

        using var response = await client.PostAsJsonAsync(Route, Request(999));

        await AssertError(response, HttpStatusCode.NotFound, "SkillNotFound", "No existe una skill con id 999.");
        Assert.IsEmpty(factory.Services.GetRequiredService<IPlayerSkillRepository>().GetAllByPlayerId(player.Id));
    }

    [TestMethod]
    public async Task InactiveSkillReturnsExplicit409WithoutPersisting()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = CreateClient(factory);
        var player = await Authenticate(factory, client);
        var skill = AddSkill(factory);
        skill.Deactivate();

        using var response = await client.PostAsJsonAsync(Route, Request(skill.Id));

        await AssertError(response, HttpStatusCode.Conflict, "InactiveSkill", $"La skill {skill.Id} está inactiva y no puede declararse.");
        Assert.IsEmpty(factory.Services.GetRequiredService<IPlayerSkillRepository>().GetAllByPlayerId(player.Id));
    }

    [TestMethod]
    public async Task DuplicateReturns409AndKeepsOriginalDeclaration()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = CreateClient(factory);
        await Authenticate(factory, client);
        var skill = AddSkill(factory);
        using var created = await client.PostAsJsonAsync(Route, Request(skill.Id));
        Assert.AreEqual(HttpStatusCode.Created, created.StatusCode);

        using var duplicate = await client.PostAsJsonAsync(Route, new { skillId = skill.Id, level = 5, declarationDate = DeclarationDate.AddDays(1) });

        await AssertError(duplicate, HttpStatusCode.Conflict, "PlayerSkillAlreadyDeclared", "La skill ya está declarada en el repertorio del jugador.");
        using var list = await client.GetAsync(Route);
        var items = await list.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(1, items.GetArrayLength());
        AssertDeclaration(items[0], skill.Id, 3, DeclarationDate);
    }

    [TestMethod]
    public async Task DeleteIsNotExposedAndDoesNotRemoveDeclaration()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = CreateClient(factory);
        await Authenticate(factory, client);
        var skill = AddSkill(factory);
        using var created = await client.PostAsJsonAsync(Route, Request(skill.Id));
        Assert.AreEqual(HttpStatusCode.Created, created.StatusCode);

        using var response = await client.DeleteAsync($"{Route}/{skill.Id}");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        using var list = await client.GetAsync(Route);
        Assert.AreEqual(1, (await list.Content.ReadFromJsonAsync<JsonElement>()).GetArrayLength());
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static async Task<User> Authenticate(WebApplicationFactory<Program> factory, HttpClient client,
        Role role = Role.Player, string nickname = "Player123")
    {
        var user = new User("Juan", "Perez", $"{nickname}@example.com", nickname, "ValidPassword#123", new DateTime(2000, 1, 1), role);
        factory.Services.GetRequiredService<IUserRepository>().Add(user);
        using var response = await client.PostAsJsonAsync("/api/v1/sessions", new { email = user.Email, password = user.Password });
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var session = await response.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Add("Authorization", session.GetProperty("token").GetString());
        return user;
    }

    private static Skill AddSkill(WebApplicationFactory<Program> factory) =>
        factory.Services.GetRequiredService<ISkillRepository>().Add(new Skill
        {
            Code = "AURA01",
            Name = "Aura farming",
            Description = "Posar con calma absoluta mientras todo explota",
            Category = SkillCategory.Gestual,
            Difficulty = 3,
        });

    private static Dictionary<string, object?> Request(int skillId) => new()
    {
        ["skillId"] = skillId,
        ["level"] = 3,
        ["declarationDate"] = DeclarationDate,
    };

    private static void AssertDeclaration(JsonElement body, int skillId, int level, DateTime date)
    {
        CollectionAssert.AreEquivalent(new[] { "skillId", "level", "declarationDate" }, body.EnumerateObject().Select(property => property.Name).ToList());
        Assert.AreEqual(skillId, body.GetProperty("skillId").GetInt32());
        Assert.AreEqual(level, body.GetProperty("level").GetInt32());
        Assert.AreEqual(date, body.GetProperty("declarationDate").GetDateTime());
    }

    private static async Task AssertError(HttpResponseMessage response, HttpStatusCode status, string error, string? message = null)
    {
        Assert.AreEqual(status, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual((int)status, body.GetProperty("status").GetInt32());
        Assert.AreEqual(error, body.GetProperty("error").GetString());
        if (message is not null)
        {
            Assert.AreEqual(message, body.GetProperty("message").GetString());
        }
    }
}
