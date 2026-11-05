using FarmeORT.IDataAccess;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FarmeORT.DataAccess;

public sealed class TransactionRunner(FarmeORTContext context, ILogger<TransactionRunner> logger) : ITransactionRunner
{
    public bool IsActive => context.Database.CurrentTransaction is not null;

    public T Execute<T>(Func<T> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);
        var resultType = typeof(T);
        if (typeof(Task).IsAssignableFrom(resultType)
            || resultType == typeof(ValueTask)
            || (resultType.IsGenericType && resultType.GetGenericTypeDefinition() == typeof(ValueTask<>)))
        {
            throw new InvalidOperationException("La operación transaccional debe devolver un resultado síncrono.");
        }

        if (IsActive)
        {
            throw new InvalidOperationException("Ya hay una transacción activa en este contexto.");
        }

        if (context.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException("La operación debe comenzar antes de modificar las entidades.");
        }

        var transaction = context.Database.BeginTransaction();
        T result;
        try
        {
            result = operation();
            transaction.Commit();
        }
        catch
        {
            TryCleanup(transaction.Rollback, "rollback");
            TryCleanup(() => context.ChangeTracker.Clear(), "ChangeTracker.Clear");
            TryCleanup(transaction.Dispose, "dispose");
            throw;
        }

        transaction.Dispose();
        return result;
    }

    private void TryCleanup(Action cleanup, string step)
    {
        try
        {
            cleanup();
        }
        catch (Exception cleanupFailure)
        {
            try
            {
                logger.LogError(cleanupFailure, "Falló {CleanupStep} al limpiar una transacción fallida.", step);
            }
            catch
            {
                // Un fallo del proveedor de logging tampoco debe reemplazar la excepción principal.
            }
        }
    }
}