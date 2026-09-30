using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class UserService : IUserService
{
    private readonly IUserRepository _repository;

    public UserService(IUserRepository repository)
    {
        _repository = repository;
    }

    public User Create(User user)
    {
        EnsureUnique(user);
        user.Elo = user.Role == Role.Player ? User.InitialPlayerElo : 0;
        _repository.Add(user);
        return user;
    }

    public User Register(User user)
    {
        EnsureUnique(user);
        _repository.Add(user);
        return user;
    }

    private void EnsureUnique(User user)
    {
        if (_repository.ExistsByEmail(user.Email))
        {
            throw new EmailAlreadyInUseException("El email ya está en uso.");
        }

        if (_repository.ExistsByNickname(user.Nickname))
        {
            throw new NicknameAlreadyInUseException("El nickname ya está en uso.");
        }

    }
}