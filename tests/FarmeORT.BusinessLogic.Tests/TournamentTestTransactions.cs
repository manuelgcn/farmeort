using FarmeORT.DataAccess;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Microsoft.Extensions.Logging.Abstractions;

namespace FarmeORT.BusinessLogic.Tests;

internal sealed class TournamentTestTransactions : ITransactionRunner
{
    public static ITransactionRunner Relational(FarmeORTContext context, out IAuditLogger audit, Action? beforeBegin = null)
    {
        var runner = new TransactionRunner(context, NullLogger<TransactionRunner>.Instance);
        audit = new AuditLogger(new AuditLogRepository(context), TimeProvider.System, runner);
        return beforeBegin is null ? runner : new InterleavedRunner(runner, beforeBegin);
    }

    // El perdedor ya leyó su agregado. SQLite necesita que el ganador confirme antes de BEGIN.
    private sealed class InterleavedRunner(ITransactionRunner runner, Action beforeBegin) : ITransactionRunner
    {
        public bool IsActive => runner.IsActive;

        public T Execute<T>(Func<T> operation)
        {
            beforeBegin();
            return runner.Execute(operation);
        }
    }

    public bool IsActive => true;

    public T Execute<T>(Func<T> operation) => operation();
}
