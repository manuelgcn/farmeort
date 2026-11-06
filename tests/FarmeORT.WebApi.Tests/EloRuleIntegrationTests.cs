using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.AspNetCore.Mvc.Testing;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class EloRuleIntegrationTests
{
    private const string Route = "/api/v1/elo-rules";

    [TestMethod]
    [DataRow("GET", "", false)]
    [DataRow("GET", "/1", false)]
    [DataRow("POST", "", false)]
    [DataRow("PUT", "/1", false)]
    [DataRow("GET", "", true)]
    [DataRow("GET", "/1", true)]
    [DataRow("POST", "", true)]
    [DataRow("PUT", "/1", true)]
    public async Task EloRuleEndpointsRequireAdministrator(string method, string path, bool asPlayer)
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        using var request = new HttpRequestMessage(new HttpMethod(method), Route + path);
        if (method is "POST" or "PUT")
        {
            request.Content = JsonContent.Create(new { name = "Blitz", kFactor = 48 });
        }

        if (asPlayer)
        {
            request.Headers.TryAddWithoutValidation("Authorization", await LoginAsNewPlayer(client));
        }

        using var response = await client.SendAsync(request);

        Assert.AreEqual(asPlayer ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task AdministratorCreatesListsAndUpdatesEloRules()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization",
            await Login(client, "admin@farmeort.local", "AdminPassword#123"));

        using var created = await client.PostAsJsonAsync(Route, new { name = "  Blitz  ", kFactor = 48 });
        Assert.AreEqual(HttpStatusCode.Created, created.StatusCode);
        var url = created.Headers.Location!.AbsolutePath;
        var rule = await created.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Blitz", rule.GetProperty("name").GetString());
        Assert.AreEqual(48, rule.GetProperty("kFactor").GetInt32());
        Assert.AreEqual($"{Route}/{rule.GetProperty("id").GetInt32()}", url);

        using var duplicated = await client.PostAsJsonAsync(Route, new { name = "BLITZ", kFactor = 16 });
        await AssertError(duplicated, HttpStatusCode.Conflict, "EloRuleNameAlreadyExists");

        using var updated = await client.PutAsJsonAsync(url, new { name = "Blitz", kFactor = 0 });
        Assert.AreEqual(HttpStatusCode.OK, updated.StatusCode);
        using var listed = await client.GetAsync(Route);
        var rules = await listed.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(2, rules.GetArrayLength());
        Assert.AreEqual(0, rules.EnumerateArray().Single(r => r.GetProperty("name").GetString() == "Blitz").GetProperty("kFactor").GetInt32());

        using var missing = await client.GetAsync($"{Route}/9999");
        await AssertError(missing, HttpStatusCode.NotFound, "EloRuleNotFound");
    }

    [TestMethod]
    [DataRow("{\"name\":\"Blitz\"}", "El factor K es requerido: kFactor.")]
    [DataRow("{\"name\":\"Blitz\",\"kFactor\":null}", "El factor K es requerido: kFactor.")]
    [DataRow("{\"name\":\"Blitz\",\"kFactor\":65}", "El factor K de la regla de ELO debe ser un entero entre 0 y 64.")]
    [DataRow("{\"kFactor\":32}", "El nombre de la regla de ELO debe tener entre 3 y 30 caracteres.")]
    public async Task InvalidRuleIsRejectedWithItsReason(string body, string message)
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization",
            await Login(client, "admin@farmeort.local", "AdminPassword#123"));

        using var response = await client.PostAsync(Route,
            new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        var error = await AssertError(response, HttpStatusCode.BadRequest, "Validation");
        Assert.AreEqual(message, error.GetProperty("message").GetString());
    }

    private static async Task<JsonElement> AssertError(HttpResponseMessage response, HttpStatusCode status, string error)
    {
        Assert.AreEqual(status, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(error, body.GetProperty("error").GetString());

        return body;
    }

    private static HttpClient CreateClient(InMemoryApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static async Task<string> LoginAsNewPlayer(HttpClient client)
    {
        using var registered = await client.PostAsJsonAsync("/api/v1/players", new
        {
            name = "Juan",
            lastName = "Perez",
            email = "juan@farmeort.com",
            nickname = "Juan123",
            password = TestCredentials.Password,
            birthDate = "2000-01-01",
        });

        return await Login(client, "juan@farmeort.com", TestCredentials.Password);
    }

    private static async Task<string> Login(HttpClient client, string email, string password)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/sessions", new { email, password });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        return body.GetProperty("token").GetString()!;
    }
}
