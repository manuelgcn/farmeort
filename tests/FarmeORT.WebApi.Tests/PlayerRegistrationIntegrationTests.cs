using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.AspNetCore.Mvc.Testing;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class PlayerRegistrationIntegrationTests
{
    [TestMethod]
    [DataRow("missing")]
    [DataRow("null")]
    [DataRow("0001-01-01")]
    public async Task Register_WithoutValidBirthDate_Returns400(string birthDate)
    {
        using var factory = new WebApplicationFactory<Program>();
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
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var request = ValidRequest();
        request[field] = value;

        using var response = await client.PostAsJsonAsync("/api/v1/players", request);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task Register_WithOneCharacterName_Returns201WithoutPassword()
    {
        using var factory = new WebApplicationFactory<Program>();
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
}
