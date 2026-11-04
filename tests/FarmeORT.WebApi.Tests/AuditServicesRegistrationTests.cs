using FarmeORT.BusinessLogic;
using FarmeORT.DataAccess;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Microsoft.Extensions.DependencyInjection;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class AuditServicesRegistrationTests
{
    [TestMethod]
    public void AuditServicesResolveFromProgramAndHaveScopedLifetimes()
    {
        using var factory = new InMemoryApiFactory();
        using var first = factory.Services.CreateScope();
        using var second = factory.Services.CreateScope();

        var logger = first.ServiceProvider.GetRequiredService<IAuditLogger>();
        var transactions = first.ServiceProvider.GetRequiredService<ITransactionRunner>();
        var repository = first.ServiceProvider.GetRequiredService<IAuditLogRepository>();
        Assert.IsInstanceOfType<AuditLogger>(logger);
        Assert.IsInstanceOfType<TransactionRunner>(transactions);
        Assert.IsInstanceOfType<AuditLogRepository>(repository);
        Assert.AreSame(logger, first.ServiceProvider.GetRequiredService<IAuditLogger>());
        Assert.AreSame(transactions, first.ServiceProvider.GetRequiredService<ITransactionRunner>());
        Assert.AreSame(repository, first.ServiceProvider.GetRequiredService<IAuditLogRepository>());
        Assert.AreNotSame(logger, second.ServiceProvider.GetRequiredService<IAuditLogger>());
        Assert.AreNotSame(transactions, second.ServiceProvider.GetRequiredService<ITransactionRunner>());
        Assert.AreNotSame(repository, second.ServiceProvider.GetRequiredService<IAuditLogRepository>());
    }
}