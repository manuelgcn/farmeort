namespace FarmeORT.Exceptions;

public class TournamentNotOpenException(string message) : BusinessRuleException(message);