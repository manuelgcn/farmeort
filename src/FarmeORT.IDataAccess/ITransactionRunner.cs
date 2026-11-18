namespace FarmeORT.IDataAccess;

public interface ITransactionRunner
{
    bool IsActive { get; }

    // Debe envolver las mutaciones y todos sus guardados, antes de la primera escritura.
    // El delegado debe terminar su trabajo dentro de Execute y devolver un resultado síncrono ya materializado.
    T Execute<T>(Func<T> operation);
}