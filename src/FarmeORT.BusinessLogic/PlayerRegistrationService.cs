using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public class PlayerRegistrationService : IUserService
{
    private readonly IUserRepository _repository;

    public PlayerRegistrationService(IUserRepository repository)
    {
        _repository = repository;
    }

    public User Register(
        string name,
        string lastName,
        string email,
        string nickname,
        string password,
        DateTime birthDate)
    {
        if (_repository.ExistsByEmail(email))
        {
            throw new EmailAlreadyInUseException("El email ya está en uso.");
        }

        if (_repository.ExistsByNickname(nickname))
        {
            throw new NicknameAlreadyInUseException("El nickname ya está en uso.");
        }

        var user = new User(name, lastName, email, nickname, password, birthDate, Role.Player)
        {
            Elo = 1200
        };

        _repository.Add(user);
        return user;
    }
}