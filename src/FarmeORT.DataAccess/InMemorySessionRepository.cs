using FarmeORT.Domain;
using FarmeORT.IDataAccess;

namespace FarmeORT.DataAccess;

public sealed class InMemorySessionRepository : ISessionRepository
{
    private readonly List<Session> _sessions = [];

    public void Add(Session session) => _sessions.Add(session);

    public Session? GetByToken(string token) =>
        _sessions.FirstOrDefault(session => string.Equals(session.Token, token, StringComparison.Ordinal));

    public void Remove(Session session) => _sessions.Remove(session);

    public void RemoveByUserId(int userId) => _sessions.RemoveAll(session => session.User.Id == userId);
}
