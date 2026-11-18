using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class TournamentIntegrationTests
{
    [TestMethod]
    public async Task CancellationAuditsEffectiveTransitionAndRejectsRepeatWithoutLog()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient();
        var admin = await LoginAsAdministrator(client);
        using var created = await SendAsync(client, HttpMethod.Post, "/api/v1/tournaments", admin, TournamentRequest(2));
        Assert.AreEqual(HttpStatusCode.Created, created.StatusCode);
        var url = created.Headers.Location!.AbsolutePath;
        using var cancelled = await SendAsync(client, HttpMethod.Patch, url, admin, new { status = "Cancelled" });
        Assert.AreEqual(HttpStatusCode.OK, cancelled.StatusCode);
        using var rejected = await SendAsync(client, HttpMethod.Patch, url, admin, new { status = "Cancelled" });
        Assert.AreEqual(HttpStatusCode.Conflict, rejected.StatusCode);
        using var scope = factory.Services.CreateScope();
        var logs = scope.ServiceProvider.GetRequiredService<IAuditLogRepository>();
        var log = logs.GetById(2);
        Assert.IsNotNull(log);
        Assert.AreEqual("Se cambió el estado del torneo: Abierto → Cancelado.", log.Description);
        Assert.AreEqual(logs.GetById(1)!.ResponsibleUserId, log.ResponsibleUserId);
        Assert.IsNull(logs.GetById(3));
    }

    [TestMethod]
    public async Task UpdateAuditsOnlyChangedValuesAndKeepsIdenticalPutWithoutEvent()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient();
        var admin = await LoginAsAdministrator(client);
        using var ruleResponse = await SendAsync(client, HttpMethod.Post, "/api/v1/elo-rules", admin,
            new { name = "Competitiva", kFactor = 64 });
        var rule = await ruleResponse.Content.ReadFromJsonAsync<JsonElement>();
        var ruleId = rule.GetProperty("id").GetInt32();
        var body = JsonSerializer.SerializeToNode(TournamentRequest(2))!.AsObject();
        var previousName = body["name"]!.GetValue<string>();
        using var created = await SendAsync(client, HttpMethod.Post, "/api/v1/tournaments", admin, body);
        Assert.AreEqual(HttpStatusCode.Created, created.StatusCode);
        var url = created.Headers.Location!.AbsolutePath;
        body["name"] = "Copa renovada";
        body["eloRuleId"] = ruleId;
        body["responsibleUserId"] = 2;
        using var updated = await SendAsync(client, HttpMethod.Put, url, admin, body);
        using var identical = await SendAsync(client, HttpMethod.Put, url, admin, body);
        Assert.AreEqual(HttpStatusCode.OK, updated.StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, identical.StatusCode);

        using var scope = factory.Services.CreateScope();
        var logs = scope.ServiceProvider.GetRequiredService<IAuditLogRepository>();
        var log = logs.GetById(2);
        Assert.IsNotNull(log);
        Assert.AreEqual($"Se modificó el torneo: Nombre: '{previousName}' → 'Copa renovada'; Regla ELO: 'Estándar (#1)' → 'Competitiva (#{ruleId})'.", log.Description);
        Assert.AreEqual(logs.GetById(1)!.ResponsibleUserId, log.ResponsibleUserId);
        Assert.IsNull(logs.GetById(3));
    }

    [TestMethod]
    public async Task CreationAuditsAuthenticatedAdministratorAndPersistedTournamentId()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient();
        var token = await LoginAsAdministrator(client);
        var body = JsonSerializer.SerializeToNode(TournamentRequest(2))!.AsObject();
        body["responsibleUserId"] = 2;
        using var response = await SendAsync(client, HttpMethod.Post, "/api/v1/tournaments", token, body);
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var actor = users.GetByEmail("admin@farmeort.local")!;
        var logs = scope.ServiceProvider.GetRequiredService<IAuditLogRepository>();
        var log = logs.GetById(1);
        Assert.IsNotNull(log);
        Assert.AreEqual(AuditEntityType.Tournament, log.EntityType);
        Assert.AreEqual(result.GetProperty("id").GetInt32(), log.EntityId);
        Assert.AreEqual(actor.Id, log.ResponsibleUserId);
        Assert.AreEqual(actor.Nickname, log.ResponsibleUser);
        Assert.AreNotEqual(result.GetProperty("organizerId").GetInt32(), log.ResponsibleUserId);
        Assert.IsNull(logs.GetById(2));
    }

    [TestMethod]
    public async Task AssignedEloRuleIsShownInWritesListAndDetail()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient();
        var admin = await LoginAsAdministrator(client);
        using var ruleResponse = await SendAsync(client, HttpMethod.Post, "/api/v1/elo-rules", admin,
            new { name = "Competitiva", kFactor = 64 });
        var rule = await ruleResponse.Content.ReadFromJsonAsync<JsonElement>();
        var body = JsonSerializer.SerializeToNode(TournamentRequest(2))!.AsObject();
        body["eloRuleId"] = rule.GetProperty("id").GetInt32();
        using var created = await SendAsync(client, HttpMethod.Post, "/api/v1/tournaments", admin, body);
        Assert.AreEqual(HttpStatusCode.Created, created.StatusCode);
        var url = created.Headers.Location!.AbsolutePath;
        Assert.AreEqual(rule.ToString(), (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("eloRule").ToString());

        body["eloRuleId"] = 1;
        using var updated = await SendAsync(client, HttpMethod.Put, url, admin, body);
        Assert.AreEqual(HttpStatusCode.OK, updated.StatusCode);
        Assert.AreEqual(1, (await updated.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("eloRule").GetProperty("id").GetInt32());
        using var listed = await client.GetAsync("/api/v1/tournaments");
        using var found = await client.GetAsync(url);
        var summary = (await listed.Content.ReadFromJsonAsync<JsonElement>())[0].GetProperty("eloRule");
        var detail = (await found.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("eloRule");
        Assert.AreEqual(summary.ToString(), detail.ToString());
        Assert.AreEqual(1, detail.GetProperty("id").GetInt32());
        Assert.AreEqual("Estándar", detail.GetProperty("name").GetString());
        Assert.AreEqual(32, detail.GetProperty("kFactor").GetInt32());
    }

    [TestMethod]
    public async Task CreatingTournamentWithUnknownEloRuleReturnsNotFound()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient();
        var body = JsonSerializer.SerializeToNode(TournamentRequest(2))!.AsObject();
        body["eloRuleId"] = 999;

        using var response = await SendAsync(client, HttpMethod.Post, "/api/v1/tournaments",
            await LoginAsAdministrator(client), body);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("EloRuleNotFound", error.GetProperty("error").GetString());
        Assert.IsEmpty(factory.Services.GetRequiredService<ITournamentRepository>().GetAll());
    }

    [TestMethod]
    public async Task CreatingTournamentWithoutEloRuleIsRejected()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient();
        var body = JsonSerializer.SerializeToNode(TournamentRequest(2))!.AsObject();
        body.Remove("eloRuleId");

        using var response = await SendAsync(client, HttpMethod.Post, "/api/v1/tournaments",
            await LoginAsAdministrator(client), body);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Validation", error.GetProperty("error").GetString());
        StringAssert.Contains(error.GetProperty("message").GetString()!, "eloRuleId");
    }

    [TestMethod]
    public async Task AdministratorCreatesUpdatesAndCancelsTournament()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        var organizerId = SeedOrganizer(factory);
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", await LoginAsAdministrator(client));

        using var created = await client.PostAsJsonAsync("/api/v1/tournaments", TournamentRequest(organizerId));
        Assert.AreEqual(HttpStatusCode.Created, created.StatusCode);
        var url = created.Headers.Location!.AbsolutePath;

        using var updated = await client.PutAsJsonAsync(url, TournamentRequest(organizerId, "Torneo de verano"));
        Assert.AreEqual(HttpStatusCode.OK, updated.StatusCode);
        using var cancelled = await client.PatchAsJsonAsync(url, new { status = "Cancelled" });
        Assert.AreEqual(HttpStatusCode.OK, cancelled.StatusCode);

        using var found = await client.GetAsync(url);
        var tournament = await found.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Torneo de verano", tournament.GetProperty("name").GetString());
        Assert.AreEqual("Cancelled", tournament.GetProperty("status").GetString());

        using var cancelledAgain = await client.PatchAsJsonAsync(url, new { status = "Cancelled" });
        Assert.AreEqual(HttpStatusCode.Conflict, cancelledAgain.StatusCode);
        var error = await cancelledAgain.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("TournamentCannotBeCancelled", error.GetProperty("error").GetString());
    }

    [TestMethod]
    public async Task UpdateOpenTournamentWithPastStartDateIsAccepted()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient();
        var admin = await LoginAsAdministrator(client);
        var organizerId = SeedOrganizer(factory);
        using var created = await SendAsync(client, HttpMethod.Post, "/api/v1/tournaments", admin, TournamentRequest(organizerId));
        Assert.AreEqual(HttpStatusCode.Created, created.StatusCode);
        var url = created.Headers.Location!.AbsolutePath;
        var pastStart = DateOnly.FromDateTime(DateTime.Today).AddDays(-3);

        using var updated = await SendAsync(client, HttpMethod.Put, url, admin,
            TournamentRequest(organizerId, "Torneo con fecha pasada", pastStart));

        Assert.AreEqual(HttpStatusCode.OK, updated.StatusCode);
        var body = await updated.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Torneo con fecha pasada", body.GetProperty("name").GetString());
        Assert.AreEqual(pastStart.ToString("yyyy-MM-dd"), body.GetProperty("startDate").GetString());
    }

    [TestMethod]
    [DataRow("POST", false)]
    [DataRow("PUT", false)]
    [DataRow("PATCH", false)]
    [DataRow("POST", true)]
    [DataRow("PUT", true)]
    [DataRow("PATCH", true)]
    public async Task TournamentWritesRequireAdministrator(string method, bool asPlayer)
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        var url = method == "POST" ? "/api/v1/tournaments" : "/api/v1/tournaments/1";
        using var request = new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = JsonContent.Create(method == "PATCH" ? new { status = "Cancelled" } : TournamentRequest(1)),
        };
        if (asPlayer)
        {
            request.Headers.TryAddWithoutValidation("Authorization", await LoginAsNewPlayer(client));
        }

        using var response = await client.SendAsync(request);

        Assert.AreEqual(asPlayer ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task SeededOrganizerCanLogIn()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });

        using var response = await client.PostAsJsonAsync("/api/v1/sessions",
            new { email = "organizador@farmeort.local", password = "OrganizerPassword#123" });

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task OrganizerSetsMandatorySkillsOfOwnTournamentAndAnyoneReadsThem()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        SeedOrganizer(factory);
        var adminToken = await Login(client, "admin@farmeort.local", "AdminPassword#123");
        using var skill = await SendAsync(client, HttpMethod.Post, "/api/v1/skills", adminToken, new
        {
            code = "GESTO01",
            name = "Gesto épico",
            description = "Un gesto que deja a todos sin aura",
            category = "Gestual",
            difficulty = 3,
        });
        var skillId = (await skill.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        using var tournament = await SendAsync(client, HttpMethod.Post, "/api/v1/tournaments", adminToken, TournamentRequest(2));
        var url = $"{tournament.Headers.Location!.AbsolutePath}/mandatory-skills";

        var organizerToken = await Login(client, "organizador@farmeort.local", "OrganizerPassword#123");
        using var set = await SendAsync(client, HttpMethod.Put, url, organizerToken, new { skillIds = new[] { skillId } });
        Assert.AreEqual(HttpStatusCode.OK, set.StatusCode);

        using var found = await client.GetAsync(url);
        var mandatorySkills = await found.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("GESTO01", mandatorySkills[0].GetProperty("code").GetString());

        var anotherOrganizerToken = await Login(client, "ana@farmeort.com", "ClaveSegura#2026");
        using var notOwner = await SendAsync(client, HttpMethod.Put, url, anotherOrganizerToken, new { skillIds = Array.Empty<int>() });
        Assert.AreEqual(HttpStatusCode.Forbidden, notOwner.StatusCode);
        using var identical = await SendAsync(client, HttpMethod.Put, url, organizerToken,
            new { skillIds = new[] { skillId }, responsibleUserId = 999 });
        Assert.AreEqual(HttpStatusCode.OK, identical.StatusCode);
        using var invalid = await SendAsync(client, HttpMethod.Put, url, organizerToken,
            new { skillIds = new[] { skillId, skillId } });
        Assert.AreEqual(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var cleared = await SendAsync(client, HttpMethod.Put, url, organizerToken,
            new { skillIds = Array.Empty<int>() });
        Assert.AreEqual(HttpStatusCode.OK, cleared.StatusCode);
        Assert.AreEqual(0, (await cleared.Content.ReadFromJsonAsync<JsonElement>()).GetArrayLength());
        using var scope = factory.Services.CreateScope();
        var actor = scope.ServiceProvider.GetRequiredService<IUserRepository>().GetByEmail("organizador@farmeort.local")!;
        var logs = scope.ServiceProvider.GetRequiredService<IAuditLogRepository>();
        var added = logs.GetById(3)!;
        var removed = logs.GetById(4)!;
        Assert.AreEqual(actor.Id, added.ResponsibleUserId);
        Assert.AreEqual(actor.Nickname, added.ResponsibleUser);
        Assert.AreEqual(actor.Id, removed.ResponsibleUserId);
        Assert.AreEqual("Se modificaron las skills obligatorias: ninguna → GESTO01.", added.Description);
        Assert.AreEqual("Se modificaron las skills obligatorias: GESTO01 → ninguna.", removed.Description);
        Assert.IsNull(logs.GetById(5));
    }

    [TestMethod]
    public async Task OpenTournamentKeepsAssociatedInactiveSkillAndRejectsANewInactiveOne()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient();
        var admin = await LoginAsAdministrator(client);
        var organizerId = SeedOrganizer(factory);
        var organizer = await Login(client, "ana@farmeort.com", "ClaveSegura#2026");

        var first = await CreateSkill(client, admin, "POSE01", "Pose epica");
        var second = await CreateSkill(client, admin, "GRITO01", "Grito de aura");
        using var tournament = await SendAsync(client, HttpMethod.Post, "/api/v1/tournaments", admin,
            TournamentRequest(organizerId));
        var url = $"{tournament.Headers.Location!.AbsolutePath}/mandatory-skills";

        using var associated = await SendAsync(client, HttpMethod.Put, url, organizer,
            new { skillIds = new[] { first, second } });
        Assert.AreEqual(HttpStatusCode.OK, associated.StatusCode);

        using var deactivated = await SendAsync(client, HttpMethod.Patch, $"/api/v1/skills/{first}", admin,
            new { isActive = false });
        Assert.AreEqual(HttpStatusCode.OK, deactivated.StatusCode);

        using var kept = await SendAsync(client, HttpMethod.Put, url, organizer,
            new { skillIds = new[] { first } });
        Assert.AreEqual(HttpStatusCode.OK, kept.StatusCode);
        var keptSkills = await kept.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(first, keptSkills[0].GetProperty("id").GetInt32());

        using var found = await client.GetAsync(url);
        Assert.AreEqual(HttpStatusCode.OK, found.StatusCode);
        var mandatorySkills = await found.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(1, mandatorySkills.GetArrayLength());
        Assert.AreEqual(first, mandatorySkills[0].GetProperty("id").GetInt32());

        var third = await CreateSkill(client, admin, "NUEVA01", "Nueva inactiva");
        using var deactivatedThird = await SendAsync(client, HttpMethod.Patch, $"/api/v1/skills/{third}", admin,
            new { isActive = false });
        Assert.AreEqual(HttpStatusCode.OK, deactivatedThird.StatusCode);

        using var rejected = await SendAsync(client, HttpMethod.Put, url, organizer,
            new { skillIds = new[] { first, third } });
        Assert.AreEqual(HttpStatusCode.Conflict, rejected.StatusCode);
        var error = await rejected.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("InactiveSkill", error.GetProperty("error").GetString());
    }

    [TestMethod]
    public async Task AnonymousDoesNotSeeCancelledTournamentsButAuthenticatedUsersDo()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        var adminToken = await LoginAsAdministrator(client);
        using var created = await SendAsync(client, HttpMethod.Post, "/api/v1/tournaments", adminToken, TournamentRequest(2));
        var url = created.Headers.Location!.AbsolutePath;
        using var cancelled = await SendAsync(client, HttpMethod.Patch, url, adminToken, new { status = "Cancelled" });

        using var anonymousList = await client.GetAsync("/api/v1/tournaments");
        Assert.AreEqual(0, (await anonymousList.Content.ReadFromJsonAsync<JsonElement>()).GetArrayLength());
        using var anonymousDetail = await client.GetAsync(url);
        Assert.AreEqual(HttpStatusCode.NotFound, anonymousDetail.StatusCode);

        var playerToken = await LoginAsNewPlayer(client);
        using var playerList = await GetAsync(client, "/api/v1/tournaments?status=Cancelled", playerToken);
        var tournament = (await playerList.Content.ReadFromJsonAsync<JsonElement>())[0];
        Assert.AreEqual("Organizador FarmeORT", tournament.GetProperty("organizerName").GetString());
        using var playerDetail = await GetAsync(client, url, playerToken);
        Assert.AreEqual(HttpStatusCode.OK, playerDetail.StatusCode);

        using var invalidToken = await GetAsync(client, "/api/v1/tournaments", "invalid-token");
        Assert.AreEqual(HttpStatusCode.Unauthorized, invalidToken.StatusCode);
    }

    [TestMethod]
    [DataRow("/api/v1/tournaments")]
    [DataRow("/api/v1/tournaments/1")]
    public async Task TournamentQueriesAreNotCached(string url)
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        using var created = await SendAsync(
            client, HttpMethod.Post, "/api/v1/tournaments", await LoginAsAdministrator(client), TournamentRequest(2));

        using var response = await client.GetAsync(url);

        Assert.IsTrue(response.Headers.CacheControl!.NoStore);
    }

    private static async Task<HttpResponseMessage> GetAsync(HttpClient client, string url, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.TryAddWithoutValidation("Authorization", token);

        return await client.SendAsync(request);
    }

    private static async Task<int> CreateSkill(HttpClient client, string token, string code, string name)
    {
        using var response = await SendAsync(client, HttpMethod.Post, "/api/v1/skills", token, new
        {
            code,
            name,
            description = "Skill para probar obligatorias",
            category = "Gestual",
            difficulty = 2,
        });
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client, HttpMethod method, string url, string token, object body)
    {
        using var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(body) };
        request.Headers.TryAddWithoutValidation("Authorization", token);

        return await client.SendAsync(request);
    }

    private static async Task<string> Login(HttpClient client, string email, string password)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/sessions", new { email, password });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        return body.GetProperty("token").GetString()!;
    }

    private static async Task<string> LoginAsNewPlayer(HttpClient client)
    {
        using var registered = await client.PostAsJsonAsync("/api/v1/players", new
        {
            name = "Juan",
            lastName = "Perez",
            email = "juan@farmeort.com",
            nickname = "Juan123",
            password = "ValidPassword#123",
            birthDate = "2000-01-01",
        });
        using var response = await client.PostAsJsonAsync("/api/v1/sessions",
            new { email = "juan@farmeort.com", password = "ValidPassword#123" });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        return body.GetProperty("token").GetString()!;
    }

    private static int SeedOrganizer(WebApplicationFactory<Program> factory)
    {
        var organizer = new User(
            "Ana", "Organizadora", "ana@farmeort.com", "AnaOrganiza", factory.Services.GetRequiredService<FarmeORT.IBusinessLogic.IPasswordHasher>().Hash("ClaveSegura#2026"),
            new DateTime(1995, 5, 10), Role.Organizer);
        factory.Services.GetRequiredService<IUserRepository>().Add(organizer);

        return organizer.Id;
    }

    private static async Task<string> LoginAsAdministrator(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/sessions",
            new { email = "admin@farmeort.local", password = "AdminPassword#123" });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        return body.GetProperty("token").GetString()!;
    }

    private static object TournamentRequest(int organizerId, string name = "Torneo de primavera", DateOnly? startDate = null)
    {
        var start = startDate ?? DateOnly.FromDateTime(DateTime.Today).AddDays(7);

        return new
        {
            code = "AURA2026",
            name,
            description = "Torneo abierto a todos los jugadores",
            startDate = start,
            endDate = start.AddDays(2),
            capacity = 8,
            organizerId,
            eloRuleId = 1,
        };
    }
}