using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.AspNetCore.Mvc.Testing;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class PlayerRegistrationIntegrationTests
{
    [TestMethod]
    public void UserServiceRegistration_UsesGeneralUserService()
    {
        using var factory = new InMemoryApiFactory();
        using var scope = Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.CreateScope(factory.Services);
        var service = Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions
            .GetRequiredService<FarmeORT.IBusinessLogic.IUserService>(scope.ServiceProvider);
        Assert.AreEqual("UserService", service.GetType().Name);
    }

    [TestMethod]
    [DataRow("email", "juan@example.com", "EmailAlreadyInUse", "El email ya está en uso.")]
    [DataRow("nickname", "chopa", "NicknameAlreadyInUse", "El nickname ya está en uso.")]
    public async Task Register_WithCaseVariantDuplicate_ReturnsSpecific409(string field, string value, string expectedError, string expectedMessage)
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        using var first = await client.PostAsJsonAsync("/api/v1/players", ValidRequest());
        Assert.AreEqual(HttpStatusCode.Created, first.StatusCode);
        var firstBody = await first.Content.ReadFromJsonAsync<JsonElement>();
        var firstId = firstBody.GetProperty("id").GetInt32();
        var duplicate = ValidRequest();
        duplicate["email"] = "other@example.com";
        duplicate["nickname"] = "OtherPlayer";
        duplicate[field] = value;

        using var response = await client.PostAsJsonAsync("/api/v1/players", duplicate);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(409, body.GetProperty("status").GetInt32());
        Assert.AreEqual(expectedError, body.GetProperty("error").GetString());
        Assert.AreEqual(expectedMessage, body.GetProperty("message").GetString());

        var next = ValidRequest();
        next["email"] = "next@example.com";
        next["nickname"] = "NextPlayer";
        using var nextResponse = await client.PostAsJsonAsync("/api/v1/players", next);
        Assert.AreEqual(HttpStatusCode.Created, nextResponse.StatusCode);
        var nextBody = await nextResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(firstId + 1, nextBody.GetProperty("id").GetInt32());
    }

    [TestMethod]
    [DataRow("missing")]
    [DataRow("null")]
    [DataRow("0001-01-01")]
    public async Task Register_WithoutValidBirthDate_Returns400(string birthDate)
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var request = ValidRequest();
        if (birthDate == "missing")
        {
            request.Remove("birthDate");
        }
        else
        {
            request["birthDate"] = birthDate == "null" ? null : birthDate;
        }

        using var response = await client.PostAsJsonAsync("/api/v1/players", request);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Validation", body.GetProperty("error").GetString());
    }

    [TestMethod]
    [DataRow("name", "   ")]
    [DataRow("email", "Juan <juan@example.com>")]
    public async Task Register_WithInvalidString_Returns400(string field, string value)
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var request = ValidRequest();
        request[field] = value;

        using var response = await client.PostAsJsonAsync("/api/v1/players", request);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task Register_WithOneCharacterName_Returns201WithoutPassword()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var request = ValidRequest();
        request["name"] = "J";

        using var response = await client.PostAsJsonAsync("/api/v1/players", request);

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("J", body.GetProperty("name").GetString());
        Assert.AreEqual("Juan@example.com", body.GetProperty("email").GetString());
        Assert.IsGreaterThan(0, body.GetProperty("id").GetInt32());
        Assert.AreEqual(1200, body.GetProperty("elo").GetInt32());
        Assert.IsFalse(body.TryGetProperty("password", out _));
        Assert.IsFalse(body.TryGetProperty("passwordHash", out _));
    }

    private static Dictionary<string, object?> ValidRequest() => new()
    {
        ["name"] = "Juan",
        ["lastName"] = "Ciapessoni",
        ["email"] = "Juan@example.com",
        ["nickname"] = "Chopa",
        ["password"] = "ValidPassword#123",
        ["birthDate"] = "2000-01-01",
    };

    [TestMethod]
    public async Task RegistrationStoresHashAndOriginalPlaintextAuthenticates()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        using var registered = await client.PostAsJsonAsync("/api/v1/players", ValidRequest());
        Assert.AreEqual(HttpStatusCode.Created, registered.StatusCode);
        var body = await registered.Content.ReadFromJsonAsync<JsonElement>();
        Assert.IsFalse(body.TryGetProperty("password", out _));
        Assert.IsFalse(body.TryGetProperty("passwordHash", out _));
        using var login = await client.PostAsJsonAsync("/api/v1/sessions",
            new { email = ValidRequest()["email"], password = TestCredentials.Password });
        Assert.AreEqual(HttpStatusCode.OK, login.StatusCode);
    }

}