using FarmeORT.Domain;

namespace FarmeORT.IDataAccess;

public interface IUserRepository
{
    void Add(User user);
    User? GetByEmail(string email);
    User? GetById(int id);
    bool ExistsByEmail(string email);
    bool ExistsByNickname(string nickname);
}