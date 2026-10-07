using System.Linq.Expressions;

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
        _users.FirstOrDefault(user => !user.IsDeleted && string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase));

    public User? GetById(int id) => _users.FirstOrDefault(user => !user.IsDeleted && user.Id == id);

    public User? GetByIdIncludingDeleted(int id) => _users.FirstOrDefault(user => user.Id == id);

    public IEnumerable<User> GetAll(Expression<Func<User, bool>> predicate) =>
        _users.AsQueryable().Where(user => !user.IsDeleted).Where(predicate).ToList();

    public void Update(User user)
    {
        // La lista guarda la misma referencia que se modificó: no hay nada que persistir hasta OD2-36.
    }

    public void Remove(User user) => user.MarkDeleted();

    public bool ExistsByEmail(string email, int? excludeUserId = null)
    {
        return _users.Any(user => user.Id != excludeUserId && string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase));
    }

    public bool ExistsByNickname(string nickname, int? excludeUserId = null)
    {
        return _users.Any(user => user.Id != excludeUserId && string.Equals(user.Nickname, nickname, StringComparison.OrdinalIgnoreCase));
    }
}