using FarmeORT.Domain;
using FarmeORT.IDataAccess;

namespace FarmeORT.DataAccess;

public class InMemoryUserRepository : IUserRepository
{
    private readonly List<User> _users = new();
    private int _nextId = 1;

    public void Add(User user)
    {
        user.Id = _nextId++;
        _users.Add(user);
    }

    public bool ExistsByEmail(string email)
    {
        return _users.Any(user => user.Email == email);
    }

    public bool ExistsByNickname(string nickname)
    {
        return _users.Any(user => user.Nickname == nickname);
    }
}
