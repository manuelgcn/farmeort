namespace FarmeORT.Exceptions;

public class TournamentCannotBeCancelledException(string message) : BusinessRuleException(message);