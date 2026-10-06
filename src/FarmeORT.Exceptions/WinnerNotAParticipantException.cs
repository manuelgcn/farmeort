namespace FarmeORT.Exceptions;

public sealed class WinnerNotAParticipantException(string message) : BusinessRuleException(message);
