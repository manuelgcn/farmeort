namespace FarmeORT.Exceptions;

public class NotRegistrationOwnerException(string message) : ForbiddenException(message);
