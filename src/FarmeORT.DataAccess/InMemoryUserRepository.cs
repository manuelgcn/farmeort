using FarmeORT.Domain;
using FarmeORT.IDataAccess;

namespace FarmeORT.DataAccess;

public sealed class InMemoryUserRepository : IUserRepository
{
    private readonly List<User> _users = new();
    private int _nextId = 1;

    public void Add(User user)
    {
        user.Id = _nextId++;
        _users.Add(user);
    }

    public User? GetByEmail(string email) =>
        _users.FirstOrDefault(user => string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase));

    public User? GetById(int id) => _users.FirstOrDefault(user => user.Id == id);

    public bool ExistsByEmail(string email)
    {
        return _users.Any(user => string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase));
    }

    public bool ExistsByNickname(string nickname)
    {
        return _users.Any(user => string.Equals(user.Nickname, nickname, StringComparison.OrdinalIgnoreCase));
    }
}