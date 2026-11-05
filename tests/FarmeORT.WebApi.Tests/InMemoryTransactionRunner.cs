using FarmeORT.IDataAccess;

namespace FarmeORT.WebApi.Tests;

// Solo coordina el estado del delegado; no simula rollback relacional.
internal sealed class InMemoryTransactionRunner : ITransactionRunner
{
    public bool IsActive { get; private set; }

    public T Execute<T>(Func<T> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);
        if (IsActive)
        {
            throw new InvalidOperationException("Ya hay una transacción activa en este scope de prueba.");
        }

        IsActive = true;
        try
        {
            return operation();
        }
        finally
        {
            IsActive = false;
        }
    }
}