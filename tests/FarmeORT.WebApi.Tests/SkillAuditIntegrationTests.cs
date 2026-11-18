using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FarmeORT.IDataAccess;

using Microsoft.Extensions.DependencyInjection;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class SkillAuditIntegrationTests
{
    [TestMethod]
    public async Task UpdatesStateChangesAndRejectionsKeepOneLogPerEffectiveOperation()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient();
        using var login = await client.PostAsJsonAsync("/api/v1/sessions", new { email = "admin@farmeort.local", password = "AdminPassword#123" });
        var session = await login.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Add("Authorization", session.GetProperty("token").GetString());
        var values = new { code = "AUDIT113", name = "Aura manual", description = "Una habilidad creada manualmente para auditoría.", category = "Gestual", difficulty = 3 };
        using var created = await client.PostAsJsonAsync("/api/v1/skills", values);
        var skill = await created.Content.ReadFromJsonAsync<JsonElement>();
        var route = $"/api/v1/skills/{skill.GetProperty("id").GetInt32()}";
        using var unchanged = await client.PutAsJsonAsync(route, values);
        Assert.AreEqual(HttpStatusCode.OK, unchanged.StatusCode);
        using var changed = await client.PutAsJsonAsync(route, new { values.code, name = "Aura cambiada", values.description, values.category, values.difficulty });
        Assert.AreEqual(HttpStatusCode.OK, changed.StatusCode);
        foreach (var active in new[] { false, false, true, true })
        {
            using var response = await client.PatchAsJsonAsync(route, new { isActive = active });
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        }

        using var duplicate = await client.PostAsJsonAsync("/api/v1/skills", values);
        Assert.AreEqual(HttpStatusCode.Conflict, duplicate.StatusCode);
        using var invalid = await client.PutAsJsonAsync(route, new { name = "x" });
        Assert.AreEqual(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var scope = factory.Services.CreateScope();
        var logs = scope.ServiceProvider.GetRequiredService<IAuditLogRepository>();
        Assert.IsNotNull(logs.GetById(4));
        Assert.IsNull(logs.GetById(5));
        Assert.AreEqual("Se modificó la skill: Nombre: 'Aura manual' → 'Aura cambiada'.", logs.GetById(2)!.Description);
        Assert.AreEqual("Se cambió el estado de la skill: Activa → Inactiva.", logs.GetById(3)!.Description);
        Assert.AreEqual("Se cambió el estado de la skill: Inactiva → Activa.", logs.GetById(4)!.Description);
        for (var id = 1; id <= 4; id++) Assert.AreEqual(session.GetProperty("user").GetProperty("id").GetInt32(), logs.GetById(id)!.ResponsibleUserId);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task WritesRequireAdministratorAndNeverAuditRejectedRequests(bool authenticated)
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient();
        if (authenticated)
        {
            using var login = await client.PostAsJsonAsync("/api/v1/sessions", new { email = "organizador@farmeort.local", password = "OrganizerPassword#123" });
            var session = await login.Content.ReadFromJsonAsync<JsonElement>();
            client.DefaultRequestHeaders.Add("Authorization", session.GetProperty("token").GetString());
        }

        foreach (var method in new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Patch })
        {
            using var request = new HttpRequestMessage(method, "/api/v1/skills" + (method == HttpMethod.Post ? "" : "/1")) { Content = JsonContent.Create(new { }) };
            using var response = await client.SendAsync(request);
            Assert.AreEqual(authenticated ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized, response.StatusCode);
        }

        using var scope = factory.Services.CreateScope();
        Assert.IsNull(scope.ServiceProvider.GetRequiredService<IAuditLogRepository>().GetById(1));
    }

    [TestMethod]
    public async Task ManualCreationRecordsExactlyOneAuditForAuthenticatedActor()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient();
        using var login = await client.PostAsJsonAsync("/api/v1/sessions", new { email = "admin@farmeort.local", password = "AdminPassword#123" });
        var session = await login.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Add("Authorization", session.GetProperty("token").GetString());
        using var response = await client.PostAsJsonAsync("/api/v1/skills", new { code = "AUDIT113", name = "Aura manual", description = "Una habilidad creada manualmente para auditoría.", category = "Gestual", difficulty = 3, responsibleUserId = 999 });
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        var skill = await response.Content.ReadFromJsonAsync<JsonElement>();
        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IAuditLogRepository>();
        var log = repository.GetById(1);
        Assert.IsNotNull(log);
        Assert.AreEqual(skill.GetProperty("id").GetInt32(), log.EntityId);
        Assert.AreEqual(session.GetProperty("user").GetProperty("id").GetInt32(), log.ResponsibleUserId);
        Assert.IsNull(repository.GetById(2));
    }
}