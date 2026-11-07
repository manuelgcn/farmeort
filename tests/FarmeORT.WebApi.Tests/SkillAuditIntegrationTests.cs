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
