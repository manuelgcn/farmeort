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
