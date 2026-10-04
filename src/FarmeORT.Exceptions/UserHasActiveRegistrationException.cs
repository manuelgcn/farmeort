namespace FarmeORT.Exceptions;

public sealed class UserHasActiveRegistrationException(string message) : BusinessRuleException(message);
