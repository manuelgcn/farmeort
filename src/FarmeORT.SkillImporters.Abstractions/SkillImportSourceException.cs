namespace FarmeORT.SkillImporters.Abstractions;

// El importador la lanza si no puede leer la fuente (no existe, mal formada...). El mensaje le llega al Administrador.
public sealed class SkillImportSourceException(string message, Exception? innerException = null) : Exception(message, innerException);
