using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FarmeORT.DataAccess;
using FarmeORT.Domain;
using FarmeORT.IDataAccess;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class UserMaintenanceIntegrationTests
{
    private WebApplicationFactory<Program> factory = null!;
    private HttpClient client = null!;
    private IUserRepository repository = null!;

    [TestInitialize]
    public void Initialize()
    {
        factory = new InMemoryApiFactory();
        client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        repository = factory.Services.GetRequiredService<IUserRepository>();
    }

    [TestCleanup]
    public void Cleanup()
    {
        client.Dispose();
        factory.Dispose();
    }

    [TestMethod]
    [DataRow("POST", null, 401)]
    [DataRow("PUT", null, 401)]
    [DataRow("LIST", null, 401)]
    [DataRow("GET", null, 401)]
    [DataRow("DELETE", null, 401)]
    [DataRow("DELETE", Role.Player, 403)]
    [DataRow("DELETE", Role.Organizer, 403)]
    [DataRow("DELETE", Role.Administrator, 204)]
    [DataRow("POST", Role.Player, 403)]
    [DataRow("PUT", Role.Player, 403)]
    [DataRow("LIST", Role.Player, 403)]
    [DataRow("GET", Role.Player, 403)]
    [DataRow("POST", Role.Organizer, 403)]
    [DataRow("PUT", Role.Organizer, 403)]
    [DataRow("LIST", Role.Organizer, 403)]
    [DataRow("GET", Role.Organizer, 403)]
    [DataRow("POST", Role.Administrator, 201)]
    [DataRow("PUT", Role.Administrator, 200)]
    [DataRow("LIST", Role.Administrator, 200)]
    [DataRow("GET", Role.Administrator, 200)]
    public async Task Endpoints_RequireAuthenticatedAdministrator(string endpoint, Role? role, int expectedStatus)
    {
        var target = Seed();
        if (role != null)
        {
            var actor = Seed("actor@example.com", "Actor123", role.Value);
            await Login(actor.Email);
        }

        var userCountBefore = repository.GetAll(u => true).Count();
        using var response = await Send(endpoint, target.Id, Request());

        Assert.AreEqual((HttpStatusCode)expectedStatus, response.StatusCode);
        if (expectedStatus is 401 or 403)
        {
            Assert.AreEqual("Target", target.Name);
            Assert.HasCount(userCountBefore, repository.GetAll(u => true).ToArray());
        }
        else if (expectedStatus != 204)
        {
            AssertNoPassword(await response.Content.ReadFromJsonAsync<JsonElement>());
        }
    }

    [TestMethod]
    [DataRow(Role.Player, 1200)]
    [DataRow(Role.Organizer, 1200)]
    [DataRow(Role.Administrator, 1200)]
    public async Task Post_CreatesEachRoleWithServerAssignedIdAndElo(Role role, int elo)
    {
        await LoginAdmin();
        var request = Request(role);
        request["id"] = 999;
        request["elo"] = 9999;
        request["skills"] = new[] { 1, 2 };

        using var response = await client.PostAsJsonAsync("/api/v1/users", request);

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertNoPassword(body);
        Assert.AreEqual(role.ToString(), body.GetProperty("role").GetString());
        Assert.AreEqual(elo, body.GetProperty("elo").GetInt32());
        var stored = repository.GetById(body.GetProperty("id").GetInt32());
        Assert.IsNotNull(stored);
        Assert.AreNotEqual(999, stored.Id);
        Assert.AreEqual(role, stored.Role);
        Assert.AreEqual(elo, stored.Elo);
        Assert.IsTrue(factory.Services.GetRequiredService<FarmeORT.IBusinessLogic.IPasswordHasher>().Verify(TestCredentials.Password, stored.PasswordHash));
        Assert.AreEqual("Updated", body.GetProperty("name").GetString());
        Assert.AreEqual("Lopez", body.GetProperty("lastName").GetString());
        Assert.AreEqual("updated@example.com", body.GetProperty("email").GetString());
        Assert.AreEqual("Updated123", body.GetProperty("nickname").GetString());
        Assert.AreEqual(new DateTime(1995, 2, 3), body.GetProperty("birthDate").GetDateTime());
        Assert.IsNotNull(response.Headers.Location);
        using var detail = await client.GetAsync(response.Headers.Location);
        Assert.AreEqual(HttpStatusCode.OK, detail.StatusCode);
        Assert.AreEqual(body.ToString(), (await detail.Content.ReadFromJsonAsync<JsonElement>()).ToString());
    }

    [TestMethod]
    [DataRow("GET")]
    [DataRow("PUT")]
    [DataRow("DELETE")]
    public async Task MissingUser_ReturnsSpecialized404(string endpoint)
    {
        await LoginAdmin();
        using var response = await Send(endpoint, 999, Request());
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("UserNotFound", body.GetProperty("error").GetString());
    }

    [TestMethod]
    public async Task Put_SelfModificationUsesSessionUserAndReturns409()
    {
        await LoginAdmin();
        var admin = repository.GetByEmail("admin@farmeort.local")!;
        var before = Snapshot(admin);
        var request = Request();
        request["actingAdminId"] = 999;

        using var response = await client.PutAsJsonAsync($"/api/v1/users/{admin.Id}?actingAdminId=999", request);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("SelfModification", body.GetProperty("error").GetString());
        Assert.AreEqual("No puede modificarse a sí mismo.", body.GetProperty("message").GetString());
        Assert.AreEqual(before, Snapshot(admin));
    }

    [TestMethod]
    [DataRow("omitted")]
    [DataRow("null")]
    [DataRow("valid")]
    [DataRow("empty")]
    public async Task Put_OptionalPasswordValidatesSuppliedValueAndPreservesElo(string password)
    {
        await LoginAdmin();
        var target = Seed();
        target.Elo = 1635;
        var before = Snapshot(target);
        var request = Request(Role.Organizer);
        if (password == "omitted")
        {
            request.Remove("password");
        }
        else
        {
            request["password"] = password switch
            {
                "null" => null,
                "empty" => "",
                _ => "NewPassword#12345",
            };
        }

        using var response = await client.PutAsJsonAsync($"/api/v1/users/{target.Id}", request);

        if (password == "empty")
        {
            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.AreEqual(before, Snapshot(target));
            return;
        }

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertNoPassword(body);
        Assert.AreEqual(target.Id, body.GetProperty("id").GetInt32());
        Assert.AreEqual(1635, body.GetProperty("elo").GetInt32());
        Assert.AreEqual("Organizer", body.GetProperty("role").GetString());
        Assert.AreSame(target, repository.GetById(target.Id));
        Assert.IsTrue(factory.Services.GetRequiredService<FarmeORT.IBusinessLogic.IPasswordHasher>().Verify(
            password == "valid" ? "NewPassword#12345" : TestCredentials.Password, target.PasswordHash));
        Assert.AreEqual("Updated", target.Name);
        Assert.AreEqual("Lopez", target.LastName);
        Assert.AreEqual("updated@example.com", target.Email);
        Assert.AreEqual("Updated123", target.Nickname);
        Assert.AreEqual(new DateTime(1995, 2, 3), target.BirthDate);
    }

    [TestMethod]
    [DataRow("POST", "email", false)]
    [DataRow("POST", "email", true)]
    [DataRow("POST", "nickname", false)]
    [DataRow("POST", "nickname", true)]
    [DataRow("PUT", "email", false)]
    [DataRow("PUT", "email", true)]
    [DataRow("PUT", "nickname", false)]
    [DataRow("PUT", "nickname", true)]
    public async Task Duplicates_ArePlatformWideCaseInsensitiveConflictsWithoutMutation(string endpoint, string field, bool changeCase)
    {
        await LoginAdmin();
        var target = Seed();
        var duplicate = Seed("duplicate@example.com", "Duplicate123", Role.Organizer);
        var before = Snapshot(target);
        var request = Request();
        var value = field == "email" ? duplicate.Email : duplicate.Nickname;
        request[field] = changeCase ? value.ToUpperInvariant() : value;

        var userCountBefore = repository.GetAll(u => true).Count();
        using var response = await Send(endpoint, target.Id, request);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(field == "email" ? "EmailAlreadyInUse" : "NicknameAlreadyInUse", body.GetProperty("error").GetString());
        Assert.AreEqual(before, Snapshot(target));
        Assert.HasCount(userCountBefore, repository.GetAll(u => true).ToArray());
    }

    [TestMethod]
    public async Task Put_KeepsOwnEmailAndNicknameIgnoringCase()
    {
        await LoginAdmin();
        var target = Seed();
        var request = Request();
        request["email"] = target.Email.ToUpperInvariant();
        request["nickname"] = target.Nickname.ToUpperInvariant();
        using var response = await client.PutAsJsonAsync($"/api/v1/users/{target.Id}", request);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(request["email"], target.Email);
        Assert.AreEqual(request["nickname"], target.Nickname);
    }

    [TestMethod]
    [DataRow("POST", "missing")]
    [DataRow("POST", "null")]
    [DataRow("POST", "invalid")]
    [DataRow("PUT", "missing")]
    [DataRow("PUT", "null")]
    [DataRow("PUT", "invalid")]
    public async Task Role_IsRequiredAndMustBeDefined(string endpoint, string role)
    {
        await LoginAdmin();
        var target = Seed();
        var before = Snapshot(target);
        var request = Request();
        if (role == "missing")
        {
            request.Remove("role");
        }
        else
        {
            request["role"] = role == "null" ? null : 99;
        }

        var userCountBefore = repository.GetAll(u => true).Count();
        using var response = await Send(endpoint, target.Id, request);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.AreEqual(before, Snapshot(target));
        Assert.HasCount(userCountBefore, repository.GetAll(u => true).ToArray());
    }

    [TestMethod]
    [DataRow("", 4)]
    [DataRow("?name=ARG", 1)]
    [DataRow("?lastName=ERE", 1)]
    [DataRow("?nickname=ARG", 1)]
    [DataRow("?name=ARG&lastName=ERE&nickname=ARG", 1)]
    [DataRow("?name=ARG&lastName=Lopez", 0)]
    [DataRow("?nickname=missing", 0)]
    public async Task GetAll_MapsPartialAndCombinedFiltersAndNeverExposesPassword(string query, int count)
    {
        await LoginAdmin();
        var target = Seed();
        var other = Seed("other@example.com", "Other123", Role.Organizer);
        other.Name = "Other";
        other.LastName = "Lopez";

        using var response = await client.GetAsync("/api/v1/users" + query);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.HasCount(count, body.EnumerateArray().ToArray());
        AssertNoPassword(body);
        if (count == 1)
        {
            Assert.AreEqual(target.Id, body[0].GetProperty("id").GetInt32());
        }
    }

    [TestMethod]
    public async Task Delete_EligibleUserReturnsEmpty204AndCannotBeQueried()
    {
        await LoginAdmin();
        var target = Seed();
        using var response = await client.DeleteAsync($"/api/v1/users/{target.Id}");
        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        Assert.AreEqual(string.Empty, await response.Content.ReadAsStringAsync());
        Assert.IsNull(repository.GetById(target.Id));
        using var detail = await client.GetAsync($"/api/v1/users/{target.Id}");
        Assert.AreEqual(HttpStatusCode.NotFound, detail.StatusCode);
        using var list = await client.GetAsync("/api/v1/users");
        var body = await list.Content.ReadFromJsonAsync<JsonElement>();
        Assert.IsFalse(body.EnumerateArray().Any(u => u.GetProperty("id").GetInt32() == target.Id));
    }

    [TestMethod]
    public async Task Delete_SelfReturnsConflictUsingSessionIdentity()
    {
        await LoginAdmin();
        var admin = repository.GetByEmail("admin@farmeort.local")!;
        using var response = await client.DeleteAsync($"/api/v1/users/{admin.Id}?actingAdminId=999");
        await AssertConflict(response, "SelfDeletion", "No puede eliminarse a sí mismo.");
        Assert.AreSame(admin, repository.GetById(admin.Id));
    }

    [TestMethod]
    public async Task Delete_UnresolvedBattleReturnsSpecializedConflict()
    {
        await LoginAdmin();
        var target = Seed();
        var battles = (InMemoryBattleRepository)factory.Services.GetRequiredService<IBattleRepository>();
        battles.MarkUserWithUnresolvedBattle(target.Id);

        using var response = await client.DeleteAsync($"/api/v1/users/{target.Id}");

        await AssertConflict(response, "UserHasUnresolvedBattles",
            "No se puede eliminar el usuario porque tiene batallas sin resolver.");
        Assert.AreSame(target, repository.GetById(target.Id));
    }

    [TestMethod]
    [DataRow(TournamentStatus.Open, false)]
    [DataRow(TournamentStatus.InProgress, false)]
    [DataRow(TournamentStatus.Finished, true)]
    [DataRow(TournamentStatus.Cancelled, true)]
    public async Task Delete_OrganizerDependsOnTournamentState(TournamentStatus status, bool allowed)
    {
        await LoginAdmin();
        var target = Seed(role: Role.Organizer);
        factory.Services.GetRequiredService<ITournamentRepository>().Add(new Tournament
        {
            OrganizerId = target.Id,
            Status = status,
        });

        using var response = await client.DeleteAsync($"/api/v1/users/{target.Id}");

        if (allowed)
        {
            Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
            Assert.AreEqual(string.Empty, await response.Content.ReadAsStringAsync());
            Assert.IsNull(repository.GetById(target.Id));
        }
        else
        {
            await AssertConflict(response, "UserOrganizesActiveTournament",
                "El usuario organiza un torneo no finalizado ni cancelado.");
            Assert.AreSame(target, repository.GetById(target.Id));
        }
    }

    private static async Task AssertConflict(HttpResponseMessage response, string error, string message)
    {
        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(409, body.GetProperty("status").GetInt32());
        Assert.AreEqual(error, body.GetProperty("error").GetString());
        Assert.AreEqual(message, body.GetProperty("message").GetString());
        Assert.IsTrue(body.TryGetProperty("details", out _));
    }

    [TestMethod]
    public async Task DeleteRevokesEverySessionPreventsLoginAndKeepsUniqueFieldsReserved()
    {
        var target = Seed(role: Role.Administrator);
        await Login(target.Email);
        var firstToken = client.DefaultRequestHeaders.GetValues("Authorization").Single();
        await Login(target.Email);
        var secondToken = client.DefaultRequestHeaders.GetValues("Authorization").Single();
        await LoginAdmin();

        using var deleted = await client.DeleteAsync($"/api/v1/users/{target.Id}");
        Assert.AreEqual(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.IsTrue(target.IsDeleted);
        foreach (var token in new[] { firstToken, secondToken })
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/users");
            request.Headers.Add("Authorization", token);
            using var response = await client.SendAsync(request);
            Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        }
        using var login = await client.PostAsJsonAsync("/api/v1/sessions", new { target.Email, Password = TestCredentials.Password });
        Assert.AreEqual(HttpStatusCode.Unauthorized, login.StatusCode);
        foreach (var field in new[] { "email", "nickname" })
        {
            var request = Request();
            request[field] = field == "email" ? target.Email : target.Nickname;
            using var duplicate = await client.PostAsJsonAsync("/api/v1/users", request);
            Assert.AreEqual(HttpStatusCode.Conflict, duplicate.StatusCode);
        }
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Put_NewPasswordRevokesOnlyTheTargetSessions(bool changesPassword)
    {
        var target = Seed(role: Role.Administrator);
        await Login(target.Email);
        var targetToken = client.DefaultRequestHeaders.GetValues("Authorization").Single();
        await LoginAdmin();
        var request = Request(Role.Administrator);
        request["password"] = changesPassword ? "NewPassword#12345" : null;

        using var updated = await client.PutAsJsonAsync($"/api/v1/users/{target.Id}", request);

        Assert.AreEqual(HttpStatusCode.OK, updated.StatusCode);
        using var query = new HttpRequestMessage(HttpMethod.Get, "/api/v1/users");
        query.Headers.Add("Authorization", targetToken);
        using var targetResponse = await client.SendAsync(query);
        Assert.AreEqual(changesPassword ? HttpStatusCode.Unauthorized : HttpStatusCode.OK, targetResponse.StatusCode);
        using var adminResponse = await client.GetAsync("/api/v1/users");
        Assert.AreEqual(HttpStatusCode.OK, adminResponse.StatusCode);
    }

    [TestMethod]
    [DataRow("self")]
    [DataRow("battle")]
    [DataRow("tournament")]
    [DataRow("registration")]
    public async Task FailedDeletePreservesSessions(string reason)
    {
        var target = Seed(role: Role.Administrator);
        await Login(target.Email);
        var token = client.DefaultRequestHeaders.GetValues("Authorization").Single();
        if (reason != "self")
        {
            await LoginAdmin();
        }
        if (reason == "battle")
        {
            ((InMemoryBattleRepository)factory.Services.GetRequiredService<IBattleRepository>())
                .MarkUserWithUnresolvedBattle(target.Id);
        }
        if (reason == "tournament")
        {
            factory.Services.GetRequiredService<ITournamentRepository>().Add(new Tournament { OrganizerId = target.Id });
        }
        if (reason == "registration")
        {
            var tournament = new Tournament { OrganizerId = 999 };
            tournament.Registrations.Add(new Registration(target));
            factory.Services.GetRequiredService<ITournamentRepository>().Add(tournament);
        }

        using var rejected = await client.DeleteAsync($"/api/v1/users/{target.Id}");
        Assert.AreEqual(HttpStatusCode.Conflict, rejected.StatusCode);
        using var query = new HttpRequestMessage(HttpMethod.Get, "/api/v1/users");
        query.Headers.Add("Authorization", token);
        using var response = await client.SendAsync(query);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsFalse(target.IsDeleted);
    }

    [TestMethod]
    [DataRow("DELETE", TournamentStatus.Open, 409)]
    [DataRow("DELETE", TournamentStatus.InProgress, 409)]
    [DataRow("DELETE", TournamentStatus.Finished, 204)]
    [DataRow("DELETE", TournamentStatus.Cancelled, 204)]
    [DataRow("PUT", TournamentStatus.Open, 409)]
    [DataRow("PUT", TournamentStatus.InProgress, 409)]
    [DataRow("PUT", TournamentStatus.Finished, 200)]
    [DataRow("PUT", TournamentStatus.Cancelled, 200)]
    public async Task AcceptedRegistrationBlocksDeleteAndRoleChangeOnlyWhileTournamentActive(string method, TournamentStatus status, int expected)
    {
        await LoginAdmin();
        var target = Seed();
        var tournament = new Tournament { OrganizerId = 999, Status = status };
        tournament.Registrations.Add(new Registration(target));
        factory.Services.GetRequiredService<ITournamentRepository>().Add(tournament);
        var before = Snapshot(target);

        using var response = await Send(method, target.Id, Request(Role.Organizer));

        Assert.AreEqual((HttpStatusCode)expected, response.StatusCode);
        if (expected == 409)
        {
            await AssertConflict(response, "UserHasActiveRegistration",
                "El usuario tiene una inscripción aceptada en un torneo no finalizado ni cancelado.");
            Assert.AreEqual(before, Snapshot(target));
        }
    }

    [TestMethod]
    public async Task ActiveOrganizerCannotChangeRoleButCanEditOtherFields()
    {
        await LoginAdmin();
        var target = Seed(role: Role.Organizer);
        factory.Services.GetRequiredService<ITournamentRepository>().Add(new Tournament { OrganizerId = target.Id });
        using var rejected = await client.PutAsJsonAsync($"/api/v1/users/{target.Id}", Request(Role.Player));
        await AssertConflict(rejected, "UserOrganizesActiveTournament", "El usuario organiza un torneo no finalizado ni cancelado.");
        using var allowed = await client.PutAsJsonAsync($"/api/v1/users/{target.Id}", Request(Role.Organizer));
        Assert.AreEqual(HttpStatusCode.OK, allowed.StatusCode);
    }

    private User Seed(string email = "target@example.com", string nickname = "Target123", Role role = Role.Player)
    {
        var user = new User("Target", "Perez", email, nickname, TestCredentials.PasswordHash, new DateTime(2000, 1, 1), role);
        repository.Add(user);
        return user;
    }

    private Task LoginAdmin() => Login("admin@farmeort.local", "AdminPassword#123");

    private async Task Login(string email, string password = "ValidPassword#123")
    {
        using var response = await client.PostAsJsonAsync("/api/v1/sessions", new { email, password });
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Remove("Authorization");
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", body.GetProperty("token").GetString());
    }

    private Task<HttpResponseMessage> Send(string endpoint, int id, Dictionary<string, object?> request) => endpoint switch
    {
        "POST" => client.PostAsJsonAsync("/api/v1/users", request),
        "PUT" => client.PutAsJsonAsync($"/api/v1/users/{id}", request),
        "DELETE" => client.DeleteAsync($"/api/v1/users/{id}"),
        "GET" => client.GetAsync($"/api/v1/users/{id}"),
        "LIST" => client.GetAsync("/api/v1/users"),
        _ => throw new InvalidOperationException(),
    };

    private static Dictionary<string, object?> Request(Role role = Role.Player) => new()
    {
        ["name"] = "Updated",
        ["lastName"] = "Lopez",
        ["email"] = "updated@example.com",
        ["nickname"] = "Updated123",
        ["password"] = "ValidPassword#123",
        ["birthDate"] = "1995-02-03",
        ["role"] = role.ToString(),
    };

    private static void AssertNoPassword(JsonElement body)
    {
        if (body.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in body.EnumerateArray())
            {
                AssertNoPassword(item);
            }
            return;
        }

        Assert.IsFalse(body.TryGetProperty("passwordHash", out _));
        Assert.HasCount(8, body.EnumerateObject().ToArray());
        Assert.IsFalse(body.EnumerateObject().Any(p => p.Name.Equals("password", StringComparison.OrdinalIgnoreCase)));
    }

    private static object Snapshot(User user) =>
        (user.Id, user.Name, user.LastName, user.Email, user.Nickname, user.PasswordHash, user.BirthDate, user.Role, user.Elo);

    [TestMethod]
    [DataRow("omitted")]
    [DataRow("null")]
    [DataRow("changed")]
    public async Task CreatedUserCanLoginAndPasswordUpdatePreservesOrReplacesCredentials(string change)
    {
        await LoginAdmin();
        using var created = await client.PostAsJsonAsync("/api/v1/users", Request());
        Assert.AreEqual(HttpStatusCode.Created, created.StatusCode);
        var body = await created.Content.ReadFromJsonAsync<JsonElement>();
        AssertNoPassword(body);
        var id = body.GetProperty("id").GetInt32();
        var originalHash = repository.GetById(id)!.PasswordHash;
        using var initialLogin = await client.PostAsJsonAsync("/api/v1/sessions",
            new { email = "updated@example.com", password = TestCredentials.Password });
        Assert.AreEqual(HttpStatusCode.OK, initialLogin.StatusCode);
        var request = Request();
        if (change == "omitted")
        {
            request.Remove("password");
        }
        else
        {
            request["password"] = change == "null" ? null : "NewPassword#12345";
        }

        using var updated = await client.PutAsJsonAsync($"/api/v1/users/{id}", request);

        Assert.AreEqual(HttpStatusCode.OK, updated.StatusCode);
        AssertNoPassword(await updated.Content.ReadFromJsonAsync<JsonElement>());
        using var oldLogin = await client.PostAsJsonAsync("/api/v1/sessions",
            new { email = "updated@example.com", password = TestCredentials.Password });
        Assert.AreEqual(change == "changed" ? HttpStatusCode.Unauthorized : HttpStatusCode.OK, oldLogin.StatusCode);
        if (change == "changed")
        {
            Assert.AreNotEqual(originalHash, repository.GetById(id)!.PasswordHash);
            using var newLogin = await client.PostAsJsonAsync("/api/v1/sessions",
                new { email = "updated@example.com", password = "NewPassword#12345" });
            Assert.AreEqual(HttpStatusCode.OK, newLogin.StatusCode);
        }
        else
        {
            Assert.AreEqual(originalHash, repository.GetById(id)!.PasswordHash);
        }
    }

}