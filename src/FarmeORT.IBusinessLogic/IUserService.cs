using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface IUserService
{
    User Register(
        string name,
        string lastName,
        string email,
        string nickname,
        string password,
        DateTime birthDate);
}
