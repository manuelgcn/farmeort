using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;

using Microsoft.AspNetCore.Http;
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

    [TestMethod]
    public async Task AdministratorReceivesOrderedHistoricalLogsWithTheirLocalOffsets()
    {
        using var factory = new InMemoryApiFactory();
        using var zonedFactory = WithTestTimeZone(factory);
        using var client = CreateClient(zonedFactory);
        var token = await Login(client, "admin@farmeort.local", "AdminPassword#123");
        using var scope = zonedFactory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IAuditLogRepository>();
        var older = repository.Add(new AuditLog(
            new DateTime(2026, 3, 8, 4, 30, 0, DateTimeKind.Utc), AuditEntityType.Tournament, 42, "Alta histórica.", 7, "OriginalOrganizer"));
        var newer = repository.Add(new AuditLog(
            new DateTime(2026, 3, 8, 5, 30, 0, DateTimeKind.Utc), AuditEntityType.Tournament, 42, "Edición histórica.", 8, "OriginalAdmin"));

        using var response = await Get(client, ValidQuery, token);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.IsFalse(string.IsNullOrWhiteSpace(content), "Expected audit JSON.");
        var logs = JsonSerializer.Deserialize<JsonElement[]>(content)!;
        Assert.HasCount(2, logs);
        CollectionAssert.AreEquivalent(
            new[] { "id", "occurredAt", "entityName", "entityId", "description", "responsibleUser" },
            logs[0].EnumerateObject().Select(property => property.Name).ToArray());
        Assert.AreEqual(newer.Id, logs[0].GetProperty("id").GetInt32());
        Assert.AreEqual("2026-03-08T03:30:00-02:00", logs[0].GetProperty("occurredAt").GetString());
        Assert.AreEqual("Tournament", logs[0].GetProperty("entityName").GetString());
        Assert.AreEqual(42, logs[0].GetProperty("entityId").GetInt32());
        Assert.AreEqual("Edición histórica.", logs[0].GetProperty("description").GetString());
        Assert.AreEqual("OriginalAdmin", logs[0].GetProperty("responsibleUser").GetString());
        Assert.AreEqual(older.Id, logs[1].GetProperty("id").GetInt32());
        Assert.AreEqual("2026-03-08T01:30:00-03:00", logs[1].GetProperty("occurredAt").GetString());
        Assert.AreEqual("OriginalOrganizer", logs[1].GetProperty("responsibleUser").GetString());
    }

    private static WebApplicationFactory<Program> WithTestTimeZone(InMemoryApiFactory factory)
    {
        var transition = new DateTime(1, 1, 1, 2, 0, 0);
        var rule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
            new DateTime(2026, 1, 1),
            new DateTime(2026, 12, 31),
            TimeSpan.FromHours(1),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(transition, 3, 8),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(transition, 11, 1));
        var zone = TimeZoneInfo.CreateCustomTimeZone(
            "AuditTest", TimeSpan.FromHours(-3), "Audit test", "Standard", "Daylight", [rule]);
        var clock = new Mock<TimeProvider>();
        clock.Setup(provider => provider.LocalTimeZone).Returns(zone);
        return factory.WithWebHostBuilder(host => host.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton(clock.Object);
        }));
    }

    [TestMethod]
    public async Task EntityNameWithDifferentCasingReturnsValidation()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var token = await Login(client, "admin@farmeort.local", "AdminPassword#123");

        using var response = await Get(client, ValidQuery.Replace("Tournament", "tournament"), token);

        await AssertError(response, HttpStatusCode.BadRequest, "Validation");
    }

    [TestMethod]
    public async Task DateWithSpaceInsteadOfTIsRejected()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var token = await Login(client, "admin@farmeort.local", "AdminPassword#123");

        using var response = await Get(client, ValidQuery.Replace(From, "2026-03-08%2000:00"), token);

        await AssertError(response, HttpStatusCode.BadRequest, "Validation");
    }

    [TestMethod]
    public async Task InvalidTokenReturnsUnauthorized()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);

        using var response = await Get(client, ValidQuery, "invalid-audit-token");

        var error = await AssertError(response, HttpStatusCode.Unauthorized, "Unauthorized");
        Assert.AreEqual("La sesión es inválida.", error.GetProperty("message").GetString());
    }

    [TestMethod]
    public async Task NoMatchesReturnsAnEmptyJsonArray()
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        var token = await Login(client, "admin@farmeort.local", "AdminPassword#123");

        using var response = await Get(client, ValidQuery, token);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("[]", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task MissingEntityIdReturnsValidation()
    {
        var error = await GetValidationError(ValidQuery.Replace("&entityId=42", string.Empty));

        Assert.AreEqual("El filtro 'entityId' es obligatorio.", error.GetProperty("message").GetString());
    }

    [TestMethod]
    public async Task EmptyEntityIdReturnsValidation()
    {
        var error = await GetValidationError(ValidQuery.Replace("entityId=42", "entityId="));

        Assert.AreEqual("El filtro 'entityId' es obligatorio.", error.GetProperty("message").GetString());
    }

    [TestMethod]
    [DataRow("entityName", null)]
    [DataRow("entityName", "")]
    [DataRow("entityName", "User")]
    [DataRow("entityName", "1")]
    [DataRow("entityName", " Tournament ")]
    [DataRow("entityId", "0")]
    [DataRow("entityId", "-1")]
    [DataRow("entityId", "1.5")]
    [DataRow("entityId", "2147483648")]
    [DataRow("from", null)]
    [DataRow("from", "")]
    [DataRow("to", null)]
    [DataRow("to", "")]
    [DataRow("from", "2026-02-30T00:00")]
    [DataRow("from", "2026-03-08")]
    [DataRow("from", "2026-03-08T00:00Z")]
    [DataRow("to", "2026-03-08T05:00+03:00")]
    [DataRow("from", "2026-03-08T00:00:00.")]
    [DataRow("from", "2026-03-08T00:00:00.12345678")]
    [DataRow("to", From)]
    [DataRow("to", "2026-03-07T23:00")]
    [DataRow("from", "2026-03-08T02:30")]
    [DataRow("to", "2026-11-01T01:30")]
    [DataRow("to", "9999-12-31T23:00")]
    public async Task InvalidFilterReturnsValidation(string key, string? value)
    {
        var filters = new Dictionary<string, string?>
        {
            ["entityName"] = "Tournament",
            ["entityId"] = "42",
            ["from"] = From,
            ["to"] = To,
        };
        if (value is null)
        {
            filters.Remove(key);
        }
        else
        {
            filters[key] = value;
        }

        await GetValidationError(QueryString.Create(filters).ToString());
    }

    private static async Task<JsonElement> GetValidationError(string query)
    {
        using var factory = new InMemoryApiFactory();
        using var zonedFactory = WithTestTimeZone(factory);
        using var client = CreateClient(zonedFactory);
        var token = await Login(client, "admin@farmeort.local", "AdminPassword#123");
        using var response = await Get(client, query, token);
        return await AssertError(response, HttpStatusCode.BadRequest, "Validation");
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