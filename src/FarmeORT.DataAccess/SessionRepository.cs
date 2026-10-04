using FarmeORT.Domain;
using FarmeORT.IDataAccess;

using Microsoft.EntityFrameworkCore;

namespace FarmeORT.DataAccess;

public sealed class SessionRepository(FarmeORTContext context) : ISessionRepository
{
    public void Add(Session session)
    {
        context.Users.Attach(session.User);
        context.Sessions.Add(session);
        context.SaveChanges();
    }

    public Session? GetByToken(string token) =>
        context.Sessions.Include(session => session.User)
            .Where(session => !session.User.IsDeleted && session.Token == token)
            .AsEnumerable()
            .FirstOrDefault(session => string.Equals(session.Token, token, StringComparison.Ordinal));

    public void Remove(Session session)
    {
        context.Sessions.Remove(session);
        context.SaveChanges();
    }

    public void RemoveByUserId(int userId)
    {
        context.Sessions.RemoveRange(context.Sessions.Where(session => EF.Property<int>(session, "UserId") == userId));
        context.SaveChanges();
    }
}
