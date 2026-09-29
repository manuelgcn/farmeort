namespace FarmeORT.Exceptions;

public sealed class NicknameAlreadyInUseException(string message) : BusinessRuleException(message);
