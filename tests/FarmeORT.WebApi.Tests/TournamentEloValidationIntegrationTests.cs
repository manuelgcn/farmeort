using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class TournamentEloValidationIntegrationTests
{
    [TestMethod]
    [DataRow("missing")]
    [DataRow("null")]
    [DataRow("0")]
    [DataRow("-1")]
    public async Task UpdatingWithoutPositiveEloRuleIdReturnsBadRequestWithoutChanges(string invalidId)
    {
        using var factory = new InMemoryApiFactory();
        using var administrator = CreateClient(factory);
        var (organizerId, tournamentId) = await CreateTournament(factory, administrator);
        var changes = JsonSerializer.SerializeToNode(TournamentRequest(organizerId, 1, "Torneo modificado"))!.AsObject();
        if (invalidId == "missing")
        {
            changes.Remove("eloRuleId");
        }
        else
        {
            changes["eloRuleId"] = invalidId == "null" ? null : int.Parse(invalidId);
        }

        using var response = await administrator.PutAsJsonAsync($"/api/v1/tournaments/{tournamentId}", changes);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Validation", error.GetProperty("error").GetString());
        StringAssert.Contains(error.GetProperty("message").GetString()!, "eloRuleId");
        var saved = factory.Services.GetRequiredService<ITournamentRepository>().GetById(tournamentId)!;
        Assert.AreEqual("Torneo original", saved.Name);
        Assert.AreEqual(1, saved.EloRuleId);
    }

    [TestMethod]
    [DataRow(TournamentStatus.InProgress)]
    [DataRow(TournamentStatus.Finished)]
    [DataRow(TournamentStatus.Cancelled)]
    public async Task ReassigningEloRuleRequiresOpenTournament(TournamentStatus status)
    {
        using var factory = new InMemoryApiFactory();
        using var administrator = CreateClient(factory);
        var (organizerId, tournamentId) = await CreateTournament(factory, administrator);
        using var createdRule = await administrator.PostAsJsonAsync("/api/v1/elo-rules", new { name = "Blitz", kFactor = 64 });
        Assert.AreEqual(HttpStatusCode.Created, createdRule.StatusCode);
        var ruleId = (await createdRule.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        var tournament = factory.Services.GetRequiredService<ITournamentRepository>().GetById(tournamentId)!;
        tournament.Status = status;

        using var response = await administrator.PutAsJsonAsync($"/api/v1/tournaments/{tournamentId}",
            TournamentRequest(organizerId, ruleId, "Torneo modificado"));

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("TournamentNotOpen", error.GetProperty("error").GetString());
        Assert.AreEqual("Torneo original", tournament.Name);
        Assert.AreEqual(1, tournament.EloRuleId);
        Assert.AreEqual(status, tournament.Status);
    }

    private static async Task<(int OrganizerId, int TournamentId)> CreateTournament(InMemoryApiFactory factory, HttpClient administrator)
    {
        using var loggedIn = await administrator.PostAsJsonAsync("/api/v1/sessions",
            new { email = "admin@farmeort.local", password = "AdminPassword#123" });
        Assert.AreEqual(HttpStatusCode.OK, loggedIn.StatusCode);
        var session = await loggedIn.Content.ReadFromJsonAsync<JsonElement>();
        administrator.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", session.GetProperty("token").GetString());
        var organizer = factory.Services.GetRequiredService<IUserRepository>().GetByEmail("organizador@farmeort.local")!;
        using var created = await administrator.PostAsJsonAsync("/api/v1/tournaments", TournamentRequest(organizer.Id, 1));
        Assert.AreEqual(HttpStatusCode.Created, created.StatusCode);
        var tournament = await created.Content.ReadFromJsonAsync<JsonElement>();
        return (organizer.Id, tournament.GetProperty("id").GetInt32());
    }

    private static object TournamentRequest(int organizerId, int eloRuleId, string name = "Torneo original")
    {
        var startDate = DateOnly.FromDateTime(DateTime.Today).AddDays(7);
        return new
        {
            code = "ELO2026",
            name,
            description = "Torneo para probar las reglas de ELO vigentes",
            startDate,
            endDate = startDate.AddDays(2),
            capacity = 4,
            organizerId,
            eloRuleId,
        };
    }

    private static HttpClient CreateClient(InMemoryApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
}
