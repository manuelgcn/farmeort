using FarmeORT.Domain;

namespace FarmeORT.IDataAccess;

public interface IUserRepository
{
    void Add(User user);
    User? GetByEmail(string email);
    bool ExistsByEmail(string email);
    bool ExistsByNickname(string nickname);
}
