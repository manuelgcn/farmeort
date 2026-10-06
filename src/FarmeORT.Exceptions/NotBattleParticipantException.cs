namespace FarmeORT.Exceptions;

public sealed class NotBattleParticipantException(string message) : ForbiddenException(message);
