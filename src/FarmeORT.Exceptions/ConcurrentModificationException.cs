namespace FarmeORT.Exceptions;

public sealed class ConcurrentModificationException() : BusinessRuleException("Los datos cambiaron mientras se procesaba la solicitud. Recargue los datos y vuelva a intentarlo.");