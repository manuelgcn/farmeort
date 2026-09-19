using FarmeORT.Domain;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public class PlayerRegistrationService
{
    private readonly IUserRepository _repository;

    public PlayerRegistrationService(IUserRepository repository)
    {
        _repository = repository;
    }

    public void Register(
        string name,
        string lastName,
        string email,
        string nickname,
        string password,
        DateTime birthDate)
    {
        var user = new User(name, lastName, email, nickname, password, birthDate, Role.Player)
        {
            Elo = 1200
        };

        _repository.Add(user);
    }
}
