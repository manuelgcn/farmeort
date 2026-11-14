using System.Linq.Expressions;

using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IDataAccess;

using Microsoft.EntityFrameworkCore;

namespace FarmeORT.DataAccess;

public sealed class UserRepository(FarmeORTContext context) : IUserRepository
{
    public void Add(User user)
    {
        context.Users.Add(user);
        SaveChanges(user);
    }

    public User? GetByEmail(string email)
    {
        var normalizedEmail = email.ToUpperInvariant();
        return context.Users.FirstOrDefault(user => !user.IsDeleted && user.Email.ToUpper() == normalizedEmail);
    }

    public User? GetById(int id) =>
        context.Users.FirstOrDefault(user => !user.IsDeleted && user.Id == id);

    public User? GetByIdIncludingDeleted(int id) => context.Users.Find(id);

    public IEnumerable<User> GetAll(Expression<Func<User, bool>> predicate) =>
        context.Users.Where(user => !user.IsDeleted).Where(predicate).ToList();

    public void Update(User user)
    {
        context.Users.Update(user);
        SaveChanges(user);
    }

    public void Remove(User user)
    {
        user.MarkDeleted();
        Update(user);
    }

    public bool ExistsByEmail(string email, int? excludeUserId = null)
    {
        var normalizedEmail = email.ToUpperInvariant();
        return context.Users.Any(user => user.Id != excludeUserId && user.Email.ToUpper() == normalizedEmail);
    }

    public bool ExistsByNickname(string nickname, int? excludeUserId = null)
    {
        var normalizedNickname = nickname.ToUpperInvariant();
        return context.Users.Any(user => user.Id != excludeUserId && user.Nickname.ToUpper() == normalizedNickname);
    }

    // Dos pedidos simultáneos pueden pasar el chequeo del servicio; el índice único rechaza al segundo.
    private void SaveChanges(User user)
    {
        try
        {
            context.SaveChanges();
        }
        catch (DbUpdateException) when (ExistsByEmail(user.Email, user.Id))
        {
            throw new EmailAlreadyInUseException("El email ya está en uso.");
        }
        catch (DbUpdateException) when (ExistsByNickname(user.Nickname, user.Id))
        {
            throw new NicknameAlreadyInUseException("El nickname ya está en uso.");
        }
    }
}
