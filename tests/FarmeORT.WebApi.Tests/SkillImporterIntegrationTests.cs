using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FarmeORT.BusinessLogic;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;
using FarmeORT.SkillImporters.Abstractions;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class SkillImporterIntegrationTests
{
    private const string Route = "/api/v1/skill-importers";
    private const string Description = "Posar con calma absoluta mientras todo explota";

    [TestMethod]
    [DataRow("GET", "", false)]
    [DataRow("POST", "/Fake/imports", false)]
    [DataRow("GET", "", true)]
    [DataRow("POST", "/Fake/imports", true)]
    public async Task SkillImporterEndpointsRequireAdministrator(string method, string path, bool asPlayer)
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        using var request = new HttpRequestMessage(new HttpMethod(method), Route + path);
        if (method == "POST")
        {
            request.Content = JsonContent.Create(new { arguments = new { path = "skills.json" } });
        }

        if (asPlayer)
        {
            request.Headers.TryAddWithoutValidation("Authorization", await LoginAsNewPlayer(client));
        }

        using var response = await client.SendAsync(request);

        Assert.AreEqual(asPlayer ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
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
