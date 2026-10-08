namespace FarmeORT.Exceptions;

public sealed class SelfModificationException(string message) : BusinessRuleException(message);