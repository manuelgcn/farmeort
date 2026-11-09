using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Moq;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class AuditLogsIntegrationTests
{
    private const string Path = "/api/v1/audit-logs";
    private const string From = "2026-03-08T00:00";
    private const string To = "2026-03-08T05:00";
    private const string ValidQuery = $"?entityName=Tournament&entityId=42&from={From}&to={To}";

    [TestMethod]
    public async Task MissingTokenReturnsUnauthorized()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);

        using var response = await Get(client, ValidQuery);

        await AssertError(response, HttpStatusCode.Unauthorized, "Unauthorized");
    }

    [TestMethod]
    public async Task OrganizerTokenReturnsForbidden()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var token = await Login(client, "organizador@farmeort.local", "OrganizerPassword#123");

        using var response = await Get(client, ValidQuery, token);

        await AssertError(response, HttpStatusCode.Forbidden, "Forbidden");
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static async Task<string> Login(HttpClient client, string email, string password)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/sessions", new { email, password });
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("token").GetString()!;
    }

    private static async Task<HttpResponseMessage> Get(HttpClient client, string query, string? token = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Path + query);
        if (token is not null)
        {
            request.Headers.Add("Authorization", token);
        }

        return await client.SendAsync(request);
    }

    private static async Task<JsonElement> AssertError(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.AreEqual(status, response.StatusCode, "Unexpected audit HTTP status.");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual((int)status, body.GetProperty("status").GetInt32());
        Assert.AreEqual(code, body.GetProperty("error").GetString());
        Assert.IsFalse(string.IsNullOrWhiteSpace(body.GetProperty("message").GetString()));
        Assert.AreEqual(JsonValueKind.Array, body.GetProperty("details").ValueKind);
        return body;
    }
}