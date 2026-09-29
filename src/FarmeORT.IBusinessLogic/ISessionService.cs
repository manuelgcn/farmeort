using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface ISessionService
{
    Session Login(string? email, string? password);
    void Logout(string token);
    User GetUserByToken(string token);
}
