namespace FarmeORT.Exceptions;

public sealed class SelfDeletionException(string message) : BusinessRuleException(message);
