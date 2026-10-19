using System.Net;

using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class CorsIntegrationTests
{
    // Origen de Cors:AllowedOrigins en appsettings.json (ng serve).
    private const string AllowedOrigin = "http://localhost:4200";

    [TestMethod]
    public async Task RequestFromAllowedOriginReceivesAccessControlAllowOrigin()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/skills");
        request.Headers.Add("Origin", AllowedOrigin);

        using var response = await client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(AllowedOrigin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [TestMethod]
    public async Task RequestFromOriginNotAllowedDoesNotReceiveAccessControlAllowOrigin()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/skills");
        request.Headers.Add("Origin", "http://not-allowed.example");

        using var response = await client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsFalse(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    // Como en la defensa: se reemplaza el origen por defecto por la IP del laboratorio sin recompilar.
    [TestMethod]
    public async Task OverriddenAllowedOriginsReplaceTheDefaultOne()
    {
        using var factory = new InMemoryApiFactory().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["Cors:AllowedOrigins:0"] = "http://10.0.0.5:4200" })));
        using var client = factory.CreateClient();

        using var lab = await GetSkillsFrom(client, "http://10.0.0.5:4200");
        using var localhost = await GetSkillsFrom(client, AllowedOrigin);

        Assert.AreEqual("http://10.0.0.5:4200", lab.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.IsFalse(localhost.Headers.Contains("Access-Control-Allow-Origin"));
    }

    // Toda llamada autenticada del front manda Authorization, así que el navegador hace antes un preflight.
    [TestMethod]
    public async Task PreflightFromAllowedOriginAllowsAuthorizationHeaderAndPatch()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/skills/1");
        request.Headers.Add("Origin", AllowedOrigin);
        request.Headers.Add("Access-Control-Request-Method", "PATCH");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");

        using var response = await client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        Assert.AreEqual(AllowedOrigin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Contains("PATCH", response.Headers.GetValues("Access-Control-Allow-Methods").Single());
        Assert.Contains("authorization", response.Headers.GetValues("Access-Control-Allow-Headers").Single());
    }

    private static async Task<HttpResponseMessage> GetSkillsFrom(HttpClient client, string origin)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/skills");
        request.Headers.Add("Origin", origin);
        return await client.SendAsync(request);
    }
}