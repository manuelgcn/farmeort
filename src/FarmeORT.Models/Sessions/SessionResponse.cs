using FarmeORT.Domain;

namespace FarmeORT.Models.Sessions;

// El front necesita id, nickname y rol para armar el menú y los guards sin otra llamada.
public sealed record SessionResponse(string Token, SessionUserResponse User)
{
    public static SessionResponse FromEntity(Session session) =>
        new(session.Token, new SessionUserResponse(session.User.Id, session.User.Nickname, session.User.Role));
}
