using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IDataAccess;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class TransactionRunnerTests
{
    [TestMethod]
    public void TaskResultIsRejectedBeforeDelegateRuns() =>
        AssertAsyncResultRejected(() => Task.CompletedTask);

    [TestMethod]
    public void GenericTaskResultIsRejectedBeforeDelegateRuns() =>
        AssertAsyncResultRejected(() => Task.FromResult(42));

    [TestMethod]
    public void ValueTaskResultIsRejectedBeforeDelegateRuns() =>
        AssertAsyncResultRejected(() => ValueTask.CompletedTask);

    [TestMethod]
    public void GenericValueTaskResultIsRejectedBeforeDelegateRuns() =>
        AssertAsyncResultRejected(() => ValueTask.FromResult(42));

    [TestMethod]
    public void PendingChangesAreRejectedBeforeTheOperationStarts()
    {
        using var database = new RepositoryDatabase();
        using var context = database.NewContext();
        context.Skills.Add(RepositoryDatabase.Skill());
        var transactions = new TransactionRunner(context, NullLogger<TransactionRunner>.Instance);
        var called = false;

        Assert.ThrowsExactly<InvalidOperationException>(() => transactions.Execute(() =>
        {
            called = true;
            return 0;
        }));

        Assert.IsFalse(called);
        Assert.IsFalse(transactions.IsActive);
        Assert.IsTrue(context.ChangeTracker.HasChanges());
        using var read = database.NewContext();
        Assert.AreEqual(0, read.Skills.Count());
    }

    [TestMethod]
    public void BusinessAndAuditSavesCommitTogetherAndReleaseTransaction()
    {
        using var database = new RepositoryDatabase();
        using var context = database.NewContext();
        ITransactionRunner transactions = new TransactionRunner(context, NullLogger<TransactionRunner>.Instance);

        var skillId = transactions.Execute(() =>
        {
            Assert.IsTrue(transactions.IsActive);
            var skill = new SkillRepository(context).Add(RepositoryDatabase.Skill());
            new AuditLogRepository(context).Add(new AuditLog(
                DateTime.UtcNow, AuditEntityType.Skill, skill.Id, "Se creó la skill.", 7, "Administrator"));
            return skill.Id;
        });

        Assert.IsFalse(transactions.IsActive);
        Assert.IsNull(context.Database.CurrentTransaction);
        using var read = database.NewContext();
        Assert.AreEqual(skillId, read.Skills.Single().Id);
        Assert.AreEqual(skillId, read.AuditLogs.Single().EntityId);
    }

    [TestMethod]
    public void BusinessFailureAfterBothSavesRollsBackAndClearsTheContext()
    {
        using var database = new RepositoryDatabase();
        using var context = database.NewContext();
        var transactions = new TransactionRunner(context, NullLogger<TransactionRunner>.Instance);
        var failure = new BusinessRuleException("La operación de negocio fue rechazada.");

        var observed = Assert.ThrowsExactly<BusinessRuleException>(() => transactions.Execute<int>(() =>
        {
            var skill = new SkillRepository(context).Add(RepositoryDatabase.Skill());
            new AuditLogRepository(context).Add(AuditLog.ForSystem(
                DateTime.UtcNow, AuditEntityType.Skill, skill.Id, "Se creó la skill.", "TestProcess"));
            throw failure;
        }));

        Assert.AreSame(failure, observed);
        Assert.IsFalse(transactions.IsActive);
        Assert.IsNull(context.Database.CurrentTransaction);
        Assert.IsEmpty(context.ChangeTracker.Entries());
        using var read = database.NewContext();
        Assert.AreEqual(0, read.Skills.Count());
        Assert.AreEqual(0, read.AuditLogs.Count());
    }

    [TestMethod]
    public void AuditSaveFailureRollsBackBusinessAndAllowsACleanNextOperation()
    {
        using var database = new RepositoryDatabase();
        using var context = database.NewContext();
        context.Database.ExecuteSqlRaw("""
            CREATE TRIGGER RejectAudit BEFORE INSERT ON AuditLogs
            WHEN NEW.Description = 'Force audit failure'
            BEGIN SELECT RAISE(ABORT, 'Audit insert rejected'); END;
            """);
        var transactions = new TransactionRunner(context, NullLogger<TransactionRunner>.Instance);

        Assert.ThrowsExactly<DbUpdateException>(() => transactions.Execute(() =>
        {
            var skill = new SkillRepository(context).Add(RepositoryDatabase.Skill());
            return new AuditLogRepository(context).Add(AuditLog.ForSystem(
                DateTime.UtcNow, AuditEntityType.Skill, skill.Id, "Force audit failure", "TestProcess"));
        }));

        Assert.IsFalse(transactions.IsActive);
        Assert.IsNull(context.Database.CurrentTransaction);
        Assert.IsEmpty(context.ChangeTracker.Entries());
        using (var read = database.NewContext())
        {
            Assert.AreEqual(0, read.Skills.Count());
            Assert.AreEqual(0, read.AuditLogs.Count());
        }

        transactions.Execute(() =>
        {
            var skill = new SkillRepository(context).Add(RepositoryDatabase.Skill("NEXT01"));
            return new AuditLogRepository(context).Add(AuditLog.ForSystem(
                DateTime.UtcNow, AuditEntityType.Skill, skill.Id, "Se creó la skill.", "TestProcess"));
        });

        Assert.IsFalse(transactions.IsActive);
        using var verified = database.NewContext();
        Assert.AreEqual("NEXT01", verified.Skills.Single().Code);
        Assert.AreEqual(verified.Skills.Single().Id, verified.AuditLogs.Single().EntityId);
    }

    [TestMethod]
    public void NestedOperationIsRejectedAndRollsBackOuterWrites()
    {
        using var database = new RepositoryDatabase();
        using var context = database.NewContext();
        var transactions = new TransactionRunner(context, NullLogger<TransactionRunner>.Instance);

        Assert.ThrowsExactly<InvalidOperationException>(() => transactions.Execute(() =>
        {
            new SkillRepository(context).Add(RepositoryDatabase.Skill());
            return transactions.Execute(() => 0);
        }));

        Assert.IsNull(context.Database.CurrentTransaction);
        Assert.IsEmpty(context.ChangeTracker.Entries());
        using var read = database.NewContext();
        Assert.AreEqual(0, read.Skills.Count());
    }

    [TestMethod]
    public void SuccessfulOperationsCanReuseTheSameContext()
    {
        using var database = new RepositoryDatabase();
        using var context = database.NewContext();
        var transactions = new TransactionRunner(context, NullLogger<TransactionRunner>.Instance);
        var first = transactions.Execute(() => new SkillRepository(context).Add(RepositoryDatabase.Skill("FIRST1")));
        var second = transactions.Execute(() => new SkillRepository(context).Add(RepositoryDatabase.Skill("SECOND1")));

        Assert.AreNotEqual(first.Id, second.Id);
        Assert.IsFalse(transactions.IsActive);
        using var read = database.NewContext();
        Assert.AreEqual(2, read.Skills.Count());
    }

    private static void AssertAsyncResultRejected<T>(Func<T> unsupportedResult)
    {
        using var database = new RepositoryDatabase();
        using var context = database.NewContext();
        var transactions = new TransactionRunner(context, NullLogger<TransactionRunner>.Instance);
        var called = false;

        Assert.ThrowsExactly<InvalidOperationException>(() => transactions.Execute(() =>
        {
            called = true;
            return unsupportedResult();
        }));

        Assert.IsFalse(called);
        Assert.IsNull(context.Database.CurrentTransaction);
    }
}