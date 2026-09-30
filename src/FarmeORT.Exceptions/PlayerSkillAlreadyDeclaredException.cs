namespace FarmeORT.Exceptions;

public sealed class PlayerSkillAlreadyDeclaredException(string message) : BusinessRuleException(message);
