using FarmeORT.BusinessLogic;
using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Microsoft.Extensions.DependencyInjection;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class AuditInMemoryIntegrationTests
{
    [TestMethod]
    public void TransactionAndRealLoggerSaveAnAuditRecordWithoutDatabaseAccess()
    {
        using var factory = new InMemoryApiFactory();
        using var scope = factory.Services.CreateScope();
        var runner = scope.ServiceProvider.GetRequiredService<ITransactionRunner>();
        var logger = scope.ServiceProvider.GetRequiredService<IAuditLogger>();
        var repository = scope.ServiceProvider.GetRequiredService<IAuditLogRepository>();
        Assert.IsInstanceOfType<AuditLogger>(logger);
        Assert.IsFalse(runner.IsActive);

        var log = runner.Execute(() =>
        {
            Assert.IsTrue(runner.IsActive);
            return logger.Record(AuditEntityType.Skill, 42, "Se creó la skill.", 7, "OriginalNickname");
        });

        Assert.IsFalse(runner.IsActive);
        Assert.IsGreaterThan(0, log.Id);
        var saved = repository.GetById(log.Id);
        Assert.IsNotNull(saved);
        Assert.AreEqual(AuditEntityType.Skill, saved.EntityType);
        Assert.AreEqual(42, saved.EntityId);
        Assert.AreEqual("Se creó la skill.", saved.Description);
        Assert.AreEqual<int?>(7, saved.ResponsibleUserId);
        Assert.AreEqual("OriginalNickname", saved.ResponsibleUser);
        Assert.AreEqual(DateTimeKind.Utc, saved.OccurredAt.Kind);
    }
}