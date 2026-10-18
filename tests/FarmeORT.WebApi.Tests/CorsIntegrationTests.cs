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
}
