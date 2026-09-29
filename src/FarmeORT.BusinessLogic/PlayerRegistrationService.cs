using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class PlayerRegistrationService : IUserService
{
    private readonly IUserRepository _repository;

    public PlayerRegistrationService(IUserRepository repository)
    {
        _repository = repository;
    }

    public User Register(User user)
    {
        if (_repository.ExistsByEmail(user.Email))
        {
            throw new EmailAlreadyInUseException("El email ya está en uso.");
        }

        if (_repository.ExistsByNickname(user.Nickname))
        {
            throw new NicknameAlreadyInUseException("El nickname ya está en uso.");
        }

        _repository.Add(user);
        return user;
    }
}