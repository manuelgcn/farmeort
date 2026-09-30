using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface IUserService
{
    User Register(User user);
    User Create(User user);
    User GetById(int id);
    IEnumerable<User> GetAll(UserFilter filter);
}