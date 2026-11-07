using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic.Tests;

internal sealed class TournamentTestTransactions : ITransactionRunner
{
    public bool IsActive => true;

    public T Execute<T>(Func<T> operation) => operation();
}
