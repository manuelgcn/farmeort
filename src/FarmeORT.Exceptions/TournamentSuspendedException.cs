namespace FarmeORT.Exceptions;

public sealed class TournamentSuspendedException(string message) : BusinessRuleException(message);
