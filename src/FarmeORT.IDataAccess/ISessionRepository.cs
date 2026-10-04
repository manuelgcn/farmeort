using FarmeORT.Domain;

namespace FarmeORT.IDataAccess;

public interface ISessionRepository
{
    void Add(Session session);
    Session? GetByToken(string token);
    void Remove(Session session);
    void RemoveByUserId(int userId);
}
