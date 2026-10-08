using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface IUserService
{
    User Register(UserCreation input);
    User Create(UserCreation input);
    User Update(User currentAdmin, int targetUserId, UserUpdate changes);
    void Delete(User currentAdmin, int targetUserId);
    User GetById(int id);
    IEnumerable<User> GetAll(UserFilter filter);
}