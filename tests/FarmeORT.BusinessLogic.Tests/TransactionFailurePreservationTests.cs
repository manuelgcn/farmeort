using FarmeORT.DataAccess;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.ChangeTracking.Internal;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

// Las sustituciones de servicios internos de EF se limitan a la inyección de fallos de estas pruebas.
#pragma warning disable EF1001
[TestClass]
public sealed class TransactionFailurePreservationTests
{
    [TestMethod]
    public void OperationFailureSurvivesRollbackFailureAndAllCleanupIsAttempted()
    {
        using var fixture = new FaultFixture();
        var primary = new ApplicationException("Operation failed");
        var secondary = new InvalidOperationException("Rollback failed");
        fixture.Transaction.Setup(t => t.Rollback()).Callback(() =>
        {
            fixture.Calls.Add("rollback");
            throw secondary;
        });

        var observed = Assert.ThrowsExactly<ApplicationException>(() =>
            fixture.Runner.Execute<int>(() => ThrowPrimary(primary)));

        Assert.AreSame(primary, observed);
        StringAssert.Contains(observed.StackTrace!, nameof(ThrowPrimary));
        CollectionAssert.AreEqual(new[] { "rollback", "clear", "dispose" }, fixture.Calls.ToArray());
        Assert.AreSame(secondary, fixture.Logger.Errors.Single());
    }

    [TestMethod]
    public void CommitFailureSurvivesRollbackFailure()
    {
        using var fixture = new FaultFixture();
        var primary = new ApplicationException("Commit failed");
        var secondary = new InvalidOperationException("Rollback failed");
        fixture.Transaction.Setup(t => t.Commit()).Callback(() => ThrowPrimary(primary));
        fixture.Transaction.Setup(t => t.Rollback()).Throws(secondary);

        var observed = Assert.ThrowsExactly<ApplicationException>(() => fixture.Runner.Execute(() => 42));

        Assert.AreSame(primary, observed);
        StringAssert.Contains(observed.StackTrace!, nameof(ThrowPrimary));
        fixture.Transaction.Verify(t => t.Dispose(), Times.Once);
        fixture.Tracker.Verify(t => t.Clear(), Times.Once);
        Assert.AreSame(secondary, fixture.Logger.Errors.Single());
    }

    [TestMethod]
    public void OperationFailureSurvivesDisposalFailure()
    {
        using var fixture = new FaultFixture();
        var primary = new ApplicationException("Operation failed");
        var secondary = new InvalidOperationException("Dispose failed");
        fixture.Transaction.Setup(t => t.Dispose()).Throws(secondary);

        var observed = Assert.ThrowsExactly<ApplicationException>(() =>
            fixture.Runner.Execute<int>(() => ThrowPrimary(primary)));

        Assert.AreSame(primary, observed);
        StringAssert.Contains(observed.StackTrace!, nameof(ThrowPrimary));
        fixture.Transaction.Verify(t => t.Rollback(), Times.Once);
        fixture.Tracker.Verify(t => t.Clear(), Times.Once);
        Assert.AreSame(secondary, fixture.Logger.Errors.Single());
    }

    [TestMethod]
    public void OperationFailureSurvivesTrackerFailureAndDisposalIsAttempted()
    {
        using var fixture = new FaultFixture();
        var primary = new ApplicationException("Operation failed");
        var secondary = new InvalidOperationException("Clear failed");
        fixture.Tracker.Setup(t => t.Clear()).Throws(secondary);

        var observed = Assert.ThrowsExactly<ApplicationException>(() =>
            fixture.Runner.Execute<int>(() => ThrowPrimary(primary)));

        Assert.AreSame(primary, observed);
        fixture.Transaction.Verify(t => t.Rollback(), Times.Once);
        fixture.Transaction.Verify(t => t.Dispose(), Times.Once);
        Assert.AreSame(secondary, fixture.Logger.Errors.Single());
    }

    [TestMethod]
    public void AllCleanupFailuresAreLoggedAndTheOriginalExceptionSurvives()
    {
        using var fixture = new FaultFixture();
        var primary = new ApplicationException("Operation failed");
        var rollback = new InvalidOperationException("Rollback failed");
        var clear = new InvalidOperationException("Clear failed");
        var dispose = new InvalidOperationException("Dispose failed");
        fixture.Transaction.Setup(t => t.Rollback()).Throws(rollback);
        fixture.Tracker.Setup(t => t.Clear()).Throws(clear);
        fixture.Transaction.Setup(t => t.Dispose()).Throws(dispose);

        var observed = Assert.ThrowsExactly<ApplicationException>(() =>
            fixture.Runner.Execute<int>(() => ThrowPrimary(primary)));

        Assert.AreSame(primary, observed);
        CollectionAssert.AreEqual(new[] { rollback, clear, dispose }, fixture.Logger.Errors.ToArray());
    }

    [TestMethod]
    public void LoggingFailureDoesNotInterruptTheRemainingCleanup()
    {
        using var fixture = new FaultFixture();
        var primary = new ApplicationException("Operation failed");
        fixture.Logger.ThrowOnLog = true;
        fixture.Transaction.Setup(t => t.Rollback()).Throws(new InvalidOperationException("Rollback failed"));

        var observed = Assert.ThrowsExactly<ApplicationException>(() =>
            fixture.Runner.Execute<int>(() => ThrowPrimary(primary)));

        Assert.AreSame(primary, observed);
        fixture.Tracker.Verify(t => t.Clear(), Times.Once);
        fixture.Transaction.Verify(t => t.Dispose(), Times.Once);
        Assert.HasCount(1, fixture.Logger.Errors);
    }

    [TestMethod]
    public void DisposalFailureAfterSuccessfulCommitPropagates()
    {
        using var fixture = new FaultFixture();
        var failure = new InvalidOperationException("Dispose failed");
        fixture.Transaction.Setup(t => t.Dispose()).Throws(failure);

        var observed = Assert.ThrowsExactly<InvalidOperationException>(() => fixture.Runner.Execute(() => 42));

        Assert.AreSame(failure, observed);
        fixture.Transaction.Verify(t => t.Commit(), Times.Once);
        fixture.Transaction.Verify(t => t.Rollback(), Times.Never);
        fixture.Tracker.Verify(t => t.Clear(), Times.Never);
    }

    [TestMethod]
    public void SuccessCommitsAndDisposesExactlyOnce()
    {
        using var fixture = new FaultFixture();

        Assert.AreEqual(42, fixture.Runner.Execute(() => 42));

        fixture.Transaction.Verify(t => t.Commit(), Times.Once);
        fixture.Transaction.Verify(t => t.Dispose(), Times.Once);
        fixture.Transaction.Verify(t => t.Rollback(), Times.Never);
        fixture.Tracker.Verify(t => t.Clear(), Times.Never);
    }

    private static int ThrowPrimary(Exception failure) => throw failure;

    private sealed class FaultFixture : IDisposable
    {
        private readonly ServiceProvider services;

        public FaultFixture()
        {
            Transaction.Setup(t => t.Rollback()).Callback(() => Calls.Add("rollback"));
            Transaction.Setup(t => t.Dispose()).Callback(() => Calls.Add("dispose"));
            var manager = new Mock<IDbContextTransactionManager>();
            manager.Setup(m => m.BeginTransaction()).Returns(Transaction.Object);
            services = new ServiceCollection()
                .AddEntityFrameworkSqlite()
                .AddScoped(_ => manager.Object)
                .AddScoped<IChangeTrackerFactory>(provider =>
                {
                    var factory = new Mock<IChangeTrackerFactory>();
                    factory.Setup(f => f.Create()).Returns(() =>
                    {
                        var context = provider.GetRequiredService<ICurrentDbContext>().Context;
                        Tracker = new Mock<ChangeTracker>(context,
                            provider.GetRequiredService<IStateManager>(),
                            provider.GetRequiredService<IChangeDetector>(),
                            context.Model,
                            provider.GetRequiredService<IEntityEntryGraphIterator>());
                        Tracker.Setup(t => t.HasChanges()).Returns(false);
                        Tracker.Setup(t => t.Clear()).Callback(() => Calls.Add("clear"));
                        return Tracker.Object;
                    });
                    return factory.Object;
                })
                .BuildServiceProvider();
            Context = new FarmeORTContext(new DbContextOptionsBuilder<FarmeORTContext>()
                .UseSqlite("Data Source=:memory:").UseInternalServiceProvider(services).Options);
            _ = Context.ChangeTracker;
            Runner = new TransactionRunner(Context, Logger);
        }

        public List<string> Calls { get; } = [];
        public Mock<IDbContextTransaction> Transaction { get; } = new();
        public Mock<ChangeTracker> Tracker { get; private set; } = null!;
        public RecordingLogger Logger { get; } = new();
        public FarmeORTContext Context { get; }
        public TransactionRunner Runner { get; }

        public void Dispose()
        {
            Context.Dispose();
            services.Dispose();
        }
    }

    private sealed class RecordingLogger : ILogger<TransactionRunner>
    {
        public List<Exception> Errors { get; } = [];
        public bool ThrowOnLog { get; set; }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state,
            Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (exception is not null)
            {
                Errors.Add(exception);
            }

            if (ThrowOnLog)
            {
                throw new InvalidOperationException("Logging failed");
            }
        }
    }
}
#pragma warning restore EF1001