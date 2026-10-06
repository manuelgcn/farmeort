namespace FarmeORT.Exceptions;

public sealed class SkillAlreadyUsedInBattleException(string message) : BusinessRuleException(message);
