using System.Security.Cryptography;

using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class SessionService(IUserRepository users, ISessionRepository sessions, IPasswordHasher passwordHasher) : ISessionService
{
    public Session Login(string? email, string? password)
    {
        var user = email is null ? null : users.GetByEmail(email);
        if (user is null || password is null || !passwordHasher.Verify(password, user.PasswordHash))
        {
            throw new UnauthorizedException("Credenciales inválidas.");
        }

        var session = new Session(Convert.ToHexString(RandomNumberGenerator.GetBytes(32)), user);
        sessions.Add(session);
        return session;
    }

    public void Logout(string token) => sessions.Remove(GetSession(token));

    public User GetUserByToken(string token) => GetSession(token).User;

    private Session GetSession(string token) =>
        sessions.GetByToken(token) ?? throw new UnauthorizedException("La sesión es inválida.");
}