using FarmeORT.Domain;

namespace FarmeORT.IDataAccess;

public interface IUserRepository
{
    void Add(User user);
}
