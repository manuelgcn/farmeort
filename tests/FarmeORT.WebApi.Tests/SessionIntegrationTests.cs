using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class SessionIntegrationTests
{
    [TestMethod]
    public async Task Login_WithCaseVariantEmailReturns200WithOpaqueTokenAndUserIdNicknameAndRole()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await Register(client);

        using var response = await client.PostAsJsonAsync("/api/v1/sessions", Credentials("juan@EXAMPLE.com"));

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.HasCount(2, body.EnumerateObject().ToList());
        var token = body.GetProperty("token").GetString();
        Assert.IsNotNull(token);
        Assert.HasCount(32, Convert.FromHexString(token));
        var session = factory.Services.GetRequiredService<ISessionRepository>().GetByToken(token);
        Assert.IsNotNull(session);
        var registered = factory.Services.GetRequiredService<IUserRepository>().GetByEmail("Juan@example.com");
        Assert.AreSame(registered, session.User);
        var user = body.GetProperty("user");
        Assert.HasCount(3, user.EnumerateObject().ToList());
        Assert.AreEqual(registered!.Id, user.GetProperty("id").GetInt32());
        Assert.AreEqual("Juan123", user.GetProperty("nickname").GetString());
        Assert.AreEqual("Player", user.GetProperty("role").GetString());
    }

    [TestMethod]
    public async Task Login_UnknownEmailAndWrongPasswordReturnIdentical401Contract()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await Register(client);

        using var unknownEmail = await client.PostAsJsonAsync("/api/v1/sessions", Credentials("unknown@example.com"));
        using var wrongPassword = await client.PostAsJsonAsync("/api/v1/sessions", Credentials(password: "WrongPassword#123"));

        await AssertError(unknownEmail, HttpStatusCode.Unauthorized, "Unauthorized", "Credenciales inválidas.");
        await AssertError(wrongPassword, HttpStatusCode.Unauthorized, "Unauthorized", "Credenciales inválidas.");
        Assert.AreEqual(await unknownEmail.Content.ReadAsStringAsync(), await wrongPassword.Content.ReadAsStringAsync());
    }

    [TestMethod]
    [DataRow("email", true)]
    [DataRow("email", false)]
    [DataRow("password", true)]
    [DataRow("password", false)]
    public async Task Login_NullOrMissingCredentialReturns400(string field, bool missing)
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await Register(client);
        var request = Credentials();
        if (missing)
        {
            request.Remove(field);
        }
        else
        {
            request[field] = null;
        }

        using var response = await client.PostAsJsonAsync("/api/v1/sessions", request);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(400, body.GetProperty("status").GetInt32());
        Assert.AreEqual("Validation", body.GetProperty("error").GetString());
        Assert.AreEqual("La solicitud tiene campos con un tipo o formato inválido.", body.GetProperty("message").GetString());
        Assert.IsTrue(body.GetProperty("details").EnumerateArray()
            .Any(detail => detail.GetString()!.StartsWith(field + ":", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    [DataRow("{")]
    [DataRow("{\"email\":123,\"password\":\"ValidPassword#123\"}")]
    [DataRow("{\"email\":\"Juan@example.com\",\"password\":123}")]
    public async Task Login_MalformedJsonOrBindingReturnsExisting400(string json)
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        using var response = await client.PostAsync("/api/v1/sessions", content);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(400, body.GetProperty("status").GetInt32());
        Assert.AreEqual("Validation", body.GetProperty("error").GetString());
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("unknown")]
    public async Task Logout_MissingEmptyOrUnknownTokenReturns401(string? token)
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        using var response = await Send(client, HttpMethod.Delete, "/api/v1/sessions", token);

        await AssertError(response, HttpStatusCode.Unauthorized, "Unauthorized", "La sesión es inválida.");
    }

    [TestMethod]
    public async Task Logout_RevokesOnlySuppliedTokenAcrossRequests()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await Register(client);
        var first = await Login(client);
        var second = await Login(client);
        Assert.AreNotEqual(first, second);

        using var before = await Send(client, HttpMethod.Get, "/__tests/session-probe", first);
        Assert.AreEqual(HttpStatusCode.OK, before.StatusCode);
        var user = await before.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Juan@example.com", user.GetProperty("email").GetString());

        using var logout = await Send(client, HttpMethod.Delete, "/api/v1/sessions", first);
        Assert.AreEqual(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.AreEqual(string.Empty, await logout.Content.ReadAsStringAsync());

        using var after = await Send(client, HttpMethod.Get, "/__tests/session-probe", first);
        using var repeatedLogout = await Send(client, HttpMethod.Delete, "/api/v1/sessions", first);
        using var otherSession = await Send(client, HttpMethod.Get, "/__tests/session-probe", second);
        await AssertError(after, HttpStatusCode.Unauthorized, "Unauthorized", "La sesión es inválida.");
        await AssertError(repeatedLogout, HttpStatusCode.Unauthorized, "Unauthorized", "La sesión es inválida.");
        Assert.AreEqual(HttpStatusCode.OK, otherSession.StatusCode);
    }

    [TestMethod]
    public async Task BearerPrefixOfValidToken_IsRejectedWithoutRevokingRawToken()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await Register(client);
        var token = await Login(client);

        using var protectedResponse = await Send(client, HttpMethod.Get, "/__tests/session-probe", $"Bearer {token}");
        using var logout = await Send(client, HttpMethod.Delete, "/api/v1/sessions", $"Bearer {token}");
        using var raw = await Send(client, HttpMethod.Get, "/__tests/session-probe", token);

        await AssertError(protectedResponse, HttpStatusCode.Unauthorized, "Unauthorized", "La sesión es inválida.");
        await AssertError(logout, HttpStatusCode.Unauthorized, "Unauthorized", "La sesión es inválida.");
        Assert.AreEqual(HttpStatusCode.OK, raw.StatusCode);
    }

    [TestMethod]
    public async Task RoleProtectedEndpoint_WithoutTokenReturns401()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        using var response = await client.GetAsync("/__tests/session-probe/administrator");

        await AssertError(response, HttpStatusCode.Unauthorized, "Unauthorized", "La sesión es inválida.");
    }

    [TestMethod]
    [DataRow(Role.Player, HttpStatusCode.Forbidden)]
    [DataRow(Role.Organizer, HttpStatusCode.Forbidden)]
    [DataRow(Role.Administrator, HttpStatusCode.OK)]
    public async Task RoleProtectedEndpoint_AuthenticatesBeforeCheckingRole(Role role, HttpStatusCode expectedStatus)
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        factory.Services.GetRequiredService<IUserRepository>().Add(new User("Juan", "Perez", "Juan@example.com",
            "Juan123", TestCredentials.PasswordHash, new DateTime(2000, 1, 1), role));
        var token = await Login(client);

        using var response = await Send(client, HttpMethod.Get, "/__tests/session-probe/administrator", token);

        Assert.AreEqual(expectedStatus, response.StatusCode);
        if (expectedStatus == HttpStatusCode.Forbidden)
        {
            await AssertError(response, expectedStatus, "Forbidden", "No tiene permisos para realizar esta acción.");
        }
    }

    [TestMethod]
    [DataRow("POST", false)]
    [DataRow("PUT", false)]
    [DataRow("PATCH", false)]
    [DataRow("POST", true)]
    [DataRow("PUT", true)]
    [DataRow("PATCH", true)]
    public async Task SkillsWrites_RequireAuthenticatedAdministrator(string method, bool authenticated)
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        string? token = null;
        if (authenticated)
        {
            await Register(client);
            token = await Login(client);
        }

        var url = method == "POST" ? "/api/v1/skills" : "/api/v1/skills/1";
        using var request = new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = JsonContent.Create(method == "PATCH" ? new { isActive = false } : ValidSkillRequest()),
        };
        if (token is not null)
        {
            request.Headers.TryAddWithoutValidation("Authorization", token);
        }

        using var response = await client.SendAsync(request);

        await AssertError(response,
            authenticated ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized,
            authenticated ? "Forbidden" : "Unauthorized",
            authenticated ? "No tiene permisos para realizar esta acción." : "La sesión es inválida.");
    }

    [TestMethod]
    public async Task Skills_SeededAdministratorCanLoginWriteAndAnonymousUsersCanRead()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        using var login = await client.PostAsJsonAsync("/api/v1/sessions",
            Credentials("admin@farmeort.local", "AdminPassword#123"));
        Assert.AreEqual(HttpStatusCode.OK, login.StatusCode);
        var session = await login.Content.ReadFromJsonAsync<JsonElement>();
        var token = session.GetProperty("token").GetString();
        Assert.IsNotNull(token);
        Assert.HasCount(32, Convert.FromHexString(token));
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", token);

        using var created = await client.PostAsJsonAsync("/api/v1/skills", ValidSkillRequest());
        Assert.AreEqual(HttpStatusCode.Created, created.StatusCode);
        var body = await created.Content.ReadFromJsonAsync<JsonElement>();
        var url = $"/api/v1/skills/{body.GetProperty("id").GetInt32()}";

        using var updated = await client.PutAsJsonAsync(url, ValidSkillRequest("Updated skill"));
        Assert.AreEqual(HttpStatusCode.OK, updated.StatusCode);
        using var deactivated = await client.PatchAsJsonAsync(url, new { isActive = false });
        Assert.AreEqual(HttpStatusCode.OK, deactivated.StatusCode);

        client.DefaultRequestHeaders.Remove("Authorization");
        using var found = await client.GetAsync(url);
        Assert.AreEqual(HttpStatusCode.OK, found.StatusCode);
        var skill = await found.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Updated skill", skill.GetProperty("name").GetString());
        Assert.IsFalse(skill.GetProperty("isActive").GetBoolean());
        using var listed = await client.GetAsync("/api/v1/skills");
        Assert.AreEqual(HttpStatusCode.OK, listed.StatusCode);
        Assert.HasCount(1, (await listed.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList());
    }

    private static object ValidSkillRequest(string name = "Test skill") => new
    {
        code = "SKILL01",
        name,
        description = "A valid skill description for authorization tests.",
        category = "Gestual",
        difficulty = 3,
    };

    private static WebApplicationFactory<Program> CreateFactory() =>
        new InMemoryApiFactory().WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddControllers().AddApplicationPart(typeof(SessionProbeController).Assembly)));

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static Dictionary<string, string?> Credentials(string email = "Juan@example.com", string password = "ValidPassword#123") =>
        new() { ["email"] = email, ["password"] = password };

    private static async Task Register(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/players", new
        {
            name = "Juan",
            lastName = "Perez",
            email = "Juan@example.com",
            nickname = "Juan123",
            password = "ValidPassword#123",
            birthDate = "2000-01-01",
        });
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
    }

    private static async Task<string> Login(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/sessions", Credentials());
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("token").GetString()!;
    }

    private static async Task<HttpResponseMessage> Send(HttpClient client, HttpMethod method, string url, string? token)
    {
        using var request = new HttpRequestMessage(method, url);
        if (token is not null)
        {
            request.Headers.TryAddWithoutValidation("Authorization", token);
        }

        return await client.SendAsync(request);
    }

    private static async Task AssertError(HttpResponseMessage response, HttpStatusCode status, string error, string message)
    {
        Assert.AreEqual(status, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual((int)status, body.GetProperty("status").GetInt32());
        Assert.AreEqual(error, body.GetProperty("error").GetString());
        Assert.AreEqual(message, body.GetProperty("message").GetString());
        Assert.HasCount(0, body.GetProperty("details").EnumerateArray().ToList());
    }
}

[ApiController]
[Route("__tests/session-probe")]
public sealed class SessionProbeController : ControllerBase
{
    [HttpGet]
    [AuthenticationFilter]
    public IActionResult Get() => Ok(new { ((User)HttpContext.Items[AuthenticatedUserContext.UserKey]!).Email });

    [HttpGet("administrator")]
    [AuthorizationFilter(Role.Administrator)]
    [AuthenticationFilter]
    public IActionResult Administrator() => Ok();
}