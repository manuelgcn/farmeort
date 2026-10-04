namespace FarmeORT.Exceptions;

public sealed class UserHasUnresolvedBattlesException(string message) : BusinessRuleException(message);
