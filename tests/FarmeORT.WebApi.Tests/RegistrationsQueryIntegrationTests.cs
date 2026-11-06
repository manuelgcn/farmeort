using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class RegistrationsQueryIntegrationTests
{
    [TestMethod]
    public async Task GetWithoutTokenReturnsUnauthorized()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        using var response = await client.GetAsync("/api/v1/registrations");

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task PlayerSeesOnlyOwnRegistrations()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var adminToken = await Login(client, "admin@farmeort.local", "AdminPassword#123");
        var tournamentUrl = await CreateTournament(client, adminToken);
        var playerToken = await RegisterAndLoginPlayer(client, "juan@farmeort.com", "Juan123");
        var otherToken = await RegisterAndLoginPlayer(client, "maria@farmeort.com", "Maria456");
        foreach (var token in new[] { playerToken, otherToken })
        {
            using var reg = new HttpRequestMessage(HttpMethod.Post, tournamentUrl + "/registrations");
            reg.Headers.TryAddWithoutValidation("Authorization", token);
            await client.SendAsync(reg);
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/registrations");
        request.Headers.TryAddWithoutValidation("Authorization", playerToken);
        using var response = await client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var entries = await response.Content.ReadFromJsonAsync<JsonElement[]>();
        Assert.HasCount(1, entries!);
        Assert.AreEqual("Juan123", entries[0].GetProperty("nickname").GetString());
        Assert.AreEqual("AURA2026", entries[0].GetProperty("tournamentCode").GetString());
        Assert.AreEqual("Accepted", entries[0].GetProperty("status").GetString());
    }

    [TestMethod]
    public async Task OrganizerSeesOnlyRegistrationsOfOwnTournaments()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var adminToken = await Login(client, "admin@farmeort.local", "AdminPassword#123");
        var tournamentUrl = await CreateTournament(client, adminToken);
        var playerToken = await RegisterAndLoginPlayer(client, "juan@farmeort.com", "Juan123");
        using var reg = new HttpRequestMessage(HttpMethod.Post, tournamentUrl + "/registrations");
        reg.Headers.TryAddWithoutValidation("Authorization", playerToken);
        await client.SendAsync(reg);
        var organizerToken = await Login(client, "organizador@farmeort.local", "OrganizerPassword#123");

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/registrations");
        request.Headers.TryAddWithoutValidation("Authorization", organizerToken);
        using var response = await client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var entries = await response.Content.ReadFromJsonAsync<JsonElement[]>();
        Assert.HasCount(1, entries!);
    }

    [TestMethod]
    public async Task AdministratorSeesAllRegistrations()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var adminToken = await Login(client, "admin@farmeort.local", "AdminPassword#123");
        var tournamentUrl = await CreateTournament(client, adminToken);
        var firstToken = await RegisterAndLoginPlayer(client, "juan@farmeort.com", "Juan123");
        var secondToken = await RegisterAndLoginPlayer(client, "maria@farmeort.com", "Maria456");
        foreach (var token in new[] { firstToken, secondToken })
        {
            using var reg = new HttpRequestMessage(HttpMethod.Post, tournamentUrl + "/registrations");
            reg.Headers.TryAddWithoutValidation("Authorization", token);
            await client.SendAsync(reg);
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/registrations");
        request.Headers.TryAddWithoutValidation("Authorization", adminToken);
        using var response = await client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var entries = await response.Content.ReadFromJsonAsync<JsonElement[]>();
        Assert.HasCount(2, entries!);
    }

    [TestMethod]
    public async Task InvalidStatusReturnsBadRequest()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var adminToken = await Login(client, "admin@farmeort.local", "AdminPassword#123");

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/registrations?status=Foo");
        request.Headers.TryAddWithoutValidation("Authorization", adminToken);
        using var response = await client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task FromAfterToReturnsBadRequest()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var adminToken = await Login(client, "admin@farmeort.local", "AdminPassword#123");

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/registrations?from=2026-10-07&to=2026-10-01");
        request.Headers.TryAddWithoutValidation("Authorization", adminToken);
        using var response = await client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task StatusFilterReturnsOnlyMatchingRegistrations()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var adminToken = await Login(client, "admin@farmeort.local", "AdminPassword#123");
        var tournamentUrl = await CreateTournament(client, adminToken);
        var playerToken = await RegisterAndLoginPlayer(client, "juan@farmeort.com", "Juan123");
        using var reg = new HttpRequestMessage(HttpMethod.Post, tournamentUrl + "/registrations");
        reg.Headers.TryAddWithoutValidation("Authorization", playerToken);
        var registered = await client.SendAsync(reg);
        var created = await registered.Content.ReadFromJsonAsync<JsonElement>();
        var cancel = new HttpRequestMessage(HttpMethod.Patch, $"{tournamentUrl}/registrations/{created.GetProperty("id").GetInt32()}");
        cancel.Headers.TryAddWithoutValidation("Authorization", playerToken);
        cancel.Content = JsonContent.Create(new { status = "Cancelled" });
        await client.SendAsync(cancel);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/registrations?status=Cancelled");
        request.Headers.TryAddWithoutValidation("Authorization", adminToken);
        using var response = await client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var entries = await response.Content.ReadFromJsonAsync<JsonElement[]>();
        Assert.HasCount(1, entries!);
        Assert.AreEqual("Cancelled", entries[0].GetProperty("status").GetString());
    }

    [TestMethod]
    public async Task OrganizerOfAnotherTournamentGetsForbidden()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var foreignOrganizer = new User(
            "Ana", "Organizadora", "ana@farmeort.com", "AnaOrganiza", "ClaveSegura#2026",
            new DateTime(1995, 5, 10), Role.Organizer);
        factory.Services.GetRequiredService<IUserRepository>().Add(foreignOrganizer);
        var adminToken = await Login(client, "admin@farmeort.local", "AdminPassword#123");
        var startDate = DateOnly.FromDateTime(DateTime.Today).AddDays(7);
        using var request0 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/tournaments");
        request0.Headers.TryAddWithoutValidation("Authorization", adminToken);
        request0.Content = JsonContent.Create(new
        {
            code = "AURA2026",
            name = "Torneo de primavera",
            description = "Torneo abierto a todos los jugadores",
            startDate,
            endDate = startDate.AddDays(2),
            capacity = 8,
            organizerId = foreignOrganizer.Id,
            eloRuleId = 1,
        });
        var tournamentPath = (await client.SendAsync(request0)).Headers.Location!.AbsolutePath;
        var organizerToken = await Login(client, "organizador@farmeort.local", "OrganizerPassword#123");

        var tournamentId = tournamentPath.Split('/').Last();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/registrations?tournamentId={tournamentId}");
        request.Headers.TryAddWithoutValidation("Authorization", organizerToken);
        using var response = await client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("NotTournamentOrganizer", error.GetProperty("error").GetString());
    }

    [TestMethod]
    public async Task UnknownTournamentGetsNotFound()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var adminToken = await Login(client, "admin@farmeort.local", "AdminPassword#123");

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/registrations?tournamentId=999");
        request.Headers.TryAddWithoutValidation("Authorization", adminToken);
        using var response = await client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("TournamentNotFound", error.GetProperty("error").GetString());
    }

    [TestMethod]
    public async Task DateRangeIncludingTodayReturnsTheRegistration()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var adminToken = await Login(client, "admin@farmeort.local", "AdminPassword#123");
        var tournamentUrl = await CreateTournament(client, adminToken);
        var playerToken = await RegisterAndLoginPlayer(client, "juan@farmeort.com", "Juan123");
        using var reg = new HttpRequestMessage(HttpMethod.Post, tournamentUrl + "/registrations");
        reg.Headers.TryAddWithoutValidation("Authorization", playerToken);
        await client.SendAsync(reg);

        var from = DateOnly.FromDateTime(DateTime.Today).AddDays(-1);
        var to = DateOnly.FromDateTime(DateTime.Today).AddDays(1);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/registrations?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
        request.Headers.TryAddWithoutValidation("Authorization", adminToken);
        using var response = await client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var entries = await response.Content.ReadFromJsonAsync<JsonElement[]>();
        Assert.HasCount(1, entries!);
    }

    private static async Task<string> CreateTournament(HttpClient client, string adminToken)
    {
        var startDate = DateOnly.FromDateTime(DateTime.Today).AddDays(7);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/tournaments");
        request.Headers.TryAddWithoutValidation("Authorization", adminToken);
        request.Content = JsonContent.Create(new
        {
            code = "AURA2026",
            name = "Torneo de primavera",
            description = "Torneo abierto a todos los jugadores",
            startDate,
            endDate = startDate.AddDays(2),
            capacity = 8,
            organizerId = 2,
            eloRuleId = 1,
        });

        var response = await client.SendAsync(request);
        var path = response.Headers.Location?.AbsolutePath;
        if (path is null)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"No se creó el torneo: {(int)response.StatusCode} {body}");
        }

        return path;
    }

    private static async Task<string> RegisterAndLoginPlayer(HttpClient client, string email, string nickname)
    {
        await client.PostAsJsonAsync("/api/v1/players", new
        {
            name = "Juan",
            lastName = "Perez",
            email,
            nickname,
            password = "ValidPassword#123",
            birthDate = "2000-01-01",
        });

        return await Login(client, email, "ValidPassword#123");
    }

    private static async Task<string> Login(HttpClient client, string email, string password)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/sessions", new { email, password });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        return body.GetProperty("token").GetString()!;
    }
}
