namespace FarmeORT.Exceptions;

public sealed class BattleNotResolvableException(string message) : BusinessRuleException(message);
