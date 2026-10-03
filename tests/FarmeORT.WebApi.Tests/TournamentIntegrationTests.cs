using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class TournamentIntegrationTests
{
    [TestMethod]
    public async Task AdministratorCreatesUpdatesAndCancelsTournament()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        var organizerId = SeedOrganizer(factory);
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", await LoginAsAdministrator(client));

        using var created = await client.PostAsJsonAsync("/api/v1/tournaments", TournamentRequest(organizerId));
        Assert.AreEqual(HttpStatusCode.Created, created.StatusCode);
        var url = created.Headers.Location!.AbsolutePath;

        using var updated = await client.PutAsJsonAsync(url, TournamentRequest(organizerId, "Torneo de verano"));
        Assert.AreEqual(HttpStatusCode.OK, updated.StatusCode);
        using var cancelled = await client.PatchAsJsonAsync(url, new { status = "Cancelled" });
        Assert.AreEqual(HttpStatusCode.OK, cancelled.StatusCode);

        using var found = await client.GetAsync(url);
        var tournament = await found.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Torneo de verano", tournament.GetProperty("name").GetString());
        Assert.AreEqual("Cancelled", tournament.GetProperty("status").GetString());

        using var cancelledAgain = await client.PatchAsJsonAsync(url, new { status = "Cancelled" });
        Assert.AreEqual(HttpStatusCode.Conflict, cancelledAgain.StatusCode);
        var error = await cancelledAgain.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("TournamentCannotBeCancelled", error.GetProperty("error").GetString());
    }

    [TestMethod]
    [DataRow("POST", false)]
    [DataRow("PUT", false)]
    [DataRow("PATCH", false)]
    [DataRow("POST", true)]
    [DataRow("PUT", true)]
    [DataRow("PATCH", true)]
    public async Task TournamentWritesRequireAdministrator(string method, bool asPlayer)
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        var url = method == "POST" ? "/api/v1/tournaments" : "/api/v1/tournaments/1";
        using var request = new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = JsonContent.Create(method == "PATCH" ? new { status = "Cancelled" } : TournamentRequest(1)),
        };
        if (asPlayer)
        {
            request.Headers.TryAddWithoutValidation("Authorization", await LoginAsNewPlayer(client));
        }

        using var response = await client.SendAsync(request);

        Assert.AreEqual(asPlayer ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task SeededOrganizerCanLogIn()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });

        using var response = await client.PostAsJsonAsync("/api/v1/sessions",
            new { email = "organizador@farmeort.local", password = "OrganizerPassword#123" });

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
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
        using var response = await client.PostAsJsonAsync("/api/v1/sessions",
            new { email = "juan@farmeort.com", password = "ValidPassword#123" });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        return body.GetProperty("token").GetString()!;
    }

    private static int SeedOrganizer(WebApplicationFactory<Program> factory)
    {
        var organizer = new User(
            "Ana", "Organizadora", "ana@farmeort.com", "AnaOrganiza", "ClaveSegura#2026",
            new DateTime(1995, 5, 10), Role.Organizer);
        factory.Services.GetRequiredService<IUserRepository>().Add(organizer);

        return organizer.Id;
    }

    private static async Task<string> LoginAsAdministrator(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/sessions",
            new { email = "admin@farmeort.local", password = "AdminPassword#123" });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        return body.GetProperty("token").GetString()!;
    }

    private static object TournamentRequest(int organizerId, string name = "Torneo de primavera")
    {
        var startDate = DateOnly.FromDateTime(DateTime.Today).AddDays(7);

        return new
        {
            code = "AURA2026",
            name,
            description = "Torneo abierto a todos los jugadores",
            startDate,
            endDate = startDate.AddDays(2),
            capacity = 8,
            organizerId,
        };
    }
}