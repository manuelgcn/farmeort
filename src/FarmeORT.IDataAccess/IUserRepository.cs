using System.Linq.Expressions;

using FarmeORT.Domain;

namespace FarmeORT.IDataAccess;

public interface IUserRepository
{
    void Add(User user);
    User? GetByEmail(string email);
    User? GetById(int id);
    User? GetByIdIncludingDeleted(int id);
    IEnumerable<User> GetAll(Expression<Func<User, bool>> predicate);
    void Update(User user);
    void Remove(User user);
    bool ExistsByEmail(string email, int? excludeUserId = null);
    bool ExistsByNickname(string nickname, int? excludeUserId = null);
}