namespace FarmeORT.Exceptions;

public sealed class BattleNotPendingException(string message) : BusinessRuleException(message);
