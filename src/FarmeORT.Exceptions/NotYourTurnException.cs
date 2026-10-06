namespace FarmeORT.Exceptions;

public sealed class NotYourTurnException(string message) : BusinessRuleException(message);
