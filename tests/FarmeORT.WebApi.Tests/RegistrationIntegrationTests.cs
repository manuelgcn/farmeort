using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.AspNetCore.Mvc.Testing;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class RegistrationIntegrationTests
{
    [TestMethod]
    public async Task PlayerRegistersToTournamentAndCancelsTheRegistration()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        var adminToken = await Login(client, "admin@farmeort.local", "AdminPassword#123");
        using var tournament = await SendAsync(client, HttpMethod.Post, "/api/v1/tournaments", adminToken, TournamentRequest());
        var url = $"{tournament.Headers.Location!.AbsolutePath}/registrations";
        var playerToken = await LoginAsNewPlayer(client);

        using var registered = await SendAsync(client, HttpMethod.Post, url, playerToken);
        Assert.AreEqual(HttpStatusCode.Created, registered.StatusCode);
        var registration = await registered.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Accepted", registration.GetProperty("status").GetString());
        Assert.AreEqual("Juan123", registration.GetProperty("nickname").GetString());

        using var registeredAgain = await SendAsync(client, HttpMethod.Post, url, playerToken);
        Assert.AreEqual(HttpStatusCode.Conflict, registeredAgain.StatusCode);
        var error = await registeredAgain.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("PlayerAlreadyRegistered", error.GetProperty("error").GetString());

        var registrationUrl = $"{url}/{registration.GetProperty("id").GetInt32()}";
        using var cancelled = await SendAsync(client, HttpMethod.Patch, registrationUrl, playerToken, new { status = "Cancelled" });
        Assert.AreEqual(HttpStatusCode.OK, cancelled.StatusCode);
        var cancelledRegistration = await cancelled.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Cancelled", cancelledRegistration.GetProperty("status").GetString());
    }

    [TestMethod]
    public async Task OnlyPlayersCanRegister()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        var adminToken = await Login(client, "admin@farmeort.local", "AdminPassword#123");
        using var tournament = await SendAsync(client, HttpMethod.Post, "/api/v1/tournaments", adminToken, TournamentRequest());
        var url = $"{tournament.Headers.Location!.AbsolutePath}/registrations";
        var organizerToken = await Login(client, "organizador@farmeort.local", "OrganizerPassword#123");

        using var asOrganizer = await SendAsync(client, HttpMethod.Post, url, organizerToken);
        using var anonymous = await client.PostAsync(url, null);

        Assert.AreEqual(HttpStatusCode.Forbidden, asOrganizer.StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client, HttpMethod method, string url, string token, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url) { Content = body is null ? null : JsonContent.Create(body) };
        request.Headers.TryAddWithoutValidation("Authorization", token);

        return await client.SendAsync(request);
    }

    private static async Task<string> Login(HttpClient client, string email, string password)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/sessions", new { email, password });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        return body.GetProperty("token").GetString()!;
    }

    private static async Task<string> LoginAsNewPlayer(HttpClient client)
    {
        using var registered = await client.PostAsJsonAsync("/api/v1/players", new
        {
            name = "Juan",
            lastName = "Perez",
            email = "juan@farmeort.com",
            nickname = "Juan123",
            password = "ValidPassword#123",
            birthDate = "2000-01-01",
        });

        return await Login(client, "juan@farmeort.com", "ValidPassword#123");
    }

    private static object TournamentRequest()
    {
        var startDate = DateOnly.FromDateTime(DateTime.Today).AddDays(7);

        return new
        {
            code = "AURA2026",
            name = "Torneo de primavera",
            description = "Torneo abierto a todos los jugadores",
            startDate,
            endDate = startDate.AddDays(2),
            capacity = 8,
            organizerId = 2,
            eloRuleId = 1,
        };
    }
}
