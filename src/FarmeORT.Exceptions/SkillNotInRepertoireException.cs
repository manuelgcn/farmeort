namespace FarmeORT.Exceptions;

public sealed class SkillNotInRepertoireException(string message) : BusinessRuleException(message);
