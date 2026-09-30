namespace FarmeORT.Exceptions;

public sealed class InactiveSkillException(string message) : BusinessRuleException(message);
