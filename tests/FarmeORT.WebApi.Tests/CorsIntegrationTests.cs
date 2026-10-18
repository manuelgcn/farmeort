using System.Net;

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
}
