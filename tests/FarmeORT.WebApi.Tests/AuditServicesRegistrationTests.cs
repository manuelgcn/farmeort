using FarmeORT.BusinessLogic;
using FarmeORT.DataAccess;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class AuditServicesRegistrationTests
{
    [TestMethod]
    public void InMemoryAuditServicesKeepTheRealLoggerAndUseMemoryLifetimes()
    {
        using var factory = new InMemoryApiFactory();
        using var first = factory.Services.CreateScope();
        using var second = factory.Services.CreateScope();

        var logger = first.ServiceProvider.GetRequiredService<IAuditLogger>();
        var runner = first.ServiceProvider.GetRequiredService<ITransactionRunner>();
        var repository = first.ServiceProvider.GetRequiredService<IAuditLogRepository>();
        Assert.IsInstanceOfType<AuditLogger>(logger);
        Assert.IsInstanceOfType<InMemoryTransactionRunner>(runner);
        Assert.IsInstanceOfType<InMemoryAuditLogRepository>(repository);
        Assert.AreSame(logger, first.ServiceProvider.GetRequiredService<IAuditLogger>());
        Assert.AreSame(runner, first.ServiceProvider.GetRequiredService<ITransactionRunner>());
        Assert.AreNotSame(logger, second.ServiceProvider.GetRequiredService<IAuditLogger>());
        Assert.AreNotSame(runner, second.ServiceProvider.GetRequiredService<ITransactionRunner>());
        Assert.AreSame(repository, second.ServiceProvider.GetRequiredService<IAuditLogRepository>());
    }

    [TestMethod]
    public void ProductionAuditServicesResolveFromProgramAndHaveScopedLifetimes()
    {
        using var factory = new ProductionAuditApiFactory();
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

    private sealed class ProductionAuditApiFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.ConfigureServices(services =>
        {
            ApiDatabaseIsolation.BlockConnections(services);
            // Aísla el bootstrap; los registros de auditoría siguen siendo los de Program.
            services.RemoveAll<IUserRepository>();
            services.AddSingleton<IUserRepository, InMemoryUserRepository>();
        });
    }
}