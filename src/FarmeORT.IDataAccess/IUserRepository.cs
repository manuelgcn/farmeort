using FarmeORT.Domain;

namespace FarmeORT.IDataAccess;

public interface IUserRepository
{
    void Add(User user);
    bool ExistsByEmail(string email);
    bool ExistsByNickname(string nickname);
}
