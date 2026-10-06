namespace FarmeORT.Exceptions;

public sealed class MandatorySkillRequiredException(string message) : BusinessRuleException(message);
