namespace FarmeORT.Exceptions;

public sealed class EmailAlreadyInUseException(string message) : BusinessRuleException(message);
