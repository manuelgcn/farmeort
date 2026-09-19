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
            throw new BusinessRuleException("Email is already in use.");
        }

        if (_repository.ExistsByNickname(nickname))
        {
            throw new BusinessRuleException("Nickname is already in use.");
        }

        var user = new User(name, lastName, email, nickname, password, birthDate, Role.Player)
        {
            Elo = 1200
        };

        _repository.Add(user);
        return user;
    }
}
