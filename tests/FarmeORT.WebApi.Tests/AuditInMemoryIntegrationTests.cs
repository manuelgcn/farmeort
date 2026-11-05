using System.Net.Http.Json;

using FarmeORT.BusinessLogic;
using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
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
            return logger.Record(AuditEntityType.Skill, 42, "Se creó la skill.", Actor());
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

    [TestMethod]
    public void OperationFailureRestoresActivityAndAllowsTheNextOperation()
    {
        using var factory = new InMemoryApiFactory();
        using var scope = factory.Services.CreateScope();
        var runner = scope.ServiceProvider.GetRequiredService<ITransactionRunner>();
        var logger = scope.ServiceProvider.GetRequiredService<IAuditLogger>();
        var failure = new ApplicationException("Operation failed");

        var observed = Assert.ThrowsExactly<ApplicationException>(() => runner.Execute<int>(() =>
        {
            Assert.IsTrue(runner.IsActive);
            throw failure;
        }));

        Assert.AreSame(failure, observed);
        Assert.IsFalse(runner.IsActive);
        Assert.ThrowsExactly<InvalidOperationException>(() =>
            logger.Record(AuditEntityType.Skill, 42, "Outside transaction", Actor("Nickname")));
        var log = runner.Execute(() => logger.Record(AuditEntityType.Skill, 42, "Next operation", Actor("Nickname")));
        Assert.IsFalse(runner.IsActive);
        Assert.IsNotNull(scope.ServiceProvider.GetRequiredService<IAuditLogRepository>().GetById(log.Id));
    }

    [TestMethod]
    public void ActiveTransactionsAreScopedAndBothScopesShareAuditStorage()
    {
        using var factory = new InMemoryApiFactory();
        using var first = factory.Services.CreateScope();
        using var second = factory.Services.CreateScope();
        var firstRunner = first.ServiceProvider.GetRequiredService<ITransactionRunner>();
        var secondRunner = second.ServiceProvider.GetRequiredService<ITransactionRunner>();
        var firstLogger = first.ServiceProvider.GetRequiredService<IAuditLogger>();
        var secondLogger = second.ServiceProvider.GetRequiredService<IAuditLogger>();
        int secondLogId = 0;

        var firstLog = firstRunner.Execute(() =>
        {
            Assert.AreSame(firstRunner, first.ServiceProvider.GetRequiredService<ITransactionRunner>());
            Assert.IsTrue(firstRunner.IsActive);
            Assert.IsFalse(secondRunner.IsActive);
            Assert.ThrowsExactly<InvalidOperationException>(() =>
                secondLogger.Record(AuditEntityType.Skill, 42, "Inactive scope", Actor("Nickname")));
            secondLogId = secondRunner.Execute(() =>
            {
                Assert.IsTrue(secondRunner.IsActive);
                return secondLogger.Record(AuditEntityType.Skill, 43, "Second scope", Actor("Nickname")).Id;
            });
            Assert.IsFalse(secondRunner.IsActive);
            Assert.IsTrue(firstRunner.IsActive);
            return firstLogger.Record(AuditEntityType.Skill, 42, "First scope", Actor("Nickname"));
        });

        Assert.IsFalse(firstRunner.IsActive);
        Assert.IsFalse(secondRunner.IsActive);
        Assert.AreNotEqual(firstLog.Id, secondLogId);
        Assert.IsNotNull(second.ServiceProvider.GetRequiredService<IAuditLogRepository>().GetById(firstLog.Id));
        Assert.IsNotNull(first.ServiceProvider.GetRequiredService<IAuditLogRepository>().GetById(secondLogId));
    }

    [TestMethod]
    public async Task AuditStorageSurvivesRequestsAndIsIsolatedBetweenFactories()
    {
        using var baseFactory = new InMemoryApiFactory();
        using var factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddSingleton<IStartupFilter, AuditRequestProbe>()));
        using var client = factory.CreateClient();

        using var response = await client.PostAsync("/_tests/audit", null);
        response.EnsureSuccessStatusCode();
        var id = await response.Content.ReadFromJsonAsync<int>();
        Assert.IsGreaterThan(0, id);
        Assert.AreEqual("Request audit", await client.GetFromJsonAsync<string>($"/_tests/audit?id={id}"));

        using var otherFactory = new InMemoryApiFactory();
        using var otherScope = otherFactory.Services.CreateScope();
        Assert.IsNull(otherScope.ServiceProvider.GetRequiredService<IAuditLogRepository>().GetById(id));
    }

    private static User Actor(string nickname = "OriginalNickname") =>
        new("Audit", "Actor", "actor@farmeort.local", nickname, "hash", new DateTime(1990, 1, 1), Role.Administrator) { Id = 7 };

    // Endpoint exclusivo del host de esta prueba; no modifica rutas ni servicios productivos.
    private sealed class AuditRequestProbe : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Map("/_tests/audit", branch => branch.Run(async context =>
            {
                var runner = context.RequestServices.GetRequiredService<ITransactionRunner>();
                Assert.IsFalse(runner.IsActive);
                if (HttpMethods.IsPost(context.Request.Method))
                {
                    var logger = context.RequestServices.GetRequiredService<IAuditLogger>();
                    var log = runner.Execute(() =>
                        logger.Record(AuditEntityType.Skill, 42, "Request audit", Actor("Nickname")));
                    Assert.IsFalse(runner.IsActive);
                    await context.Response.WriteAsJsonAsync(log.Id);
                }
                else
                {
                    var repository = context.RequestServices.GetRequiredService<IAuditLogRepository>();
                    Assert.IsTrue(int.TryParse(context.Request.Query["id"], out var id));
                    var saved = repository.GetById(id);
                    Assert.IsNotNull(saved);
                    await context.Response.WriteAsJsonAsync(saved.Description);
                }
            }));
            next(app);
        };
    }
}