using System.Linq.Expressions;

using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class UserService : IUserService
{
    private readonly IUserRepository _repository;
    private readonly IBattleRepository battles;
    private readonly ITournamentRepository tournaments;
    private readonly ISessionRepository sessions;

    public UserService(IUserRepository repository, IBattleRepository battles, ITournamentRepository tournaments,
        ISessionRepository sessions)
    {
        _repository = repository;
        this.battles = battles;
        this.tournaments = tournaments;
        this.sessions = sessions;
    }

    public User Create(User user)
    {
        EnsureUnique(user);
        user.Elo = user.Role == Role.Player ? User.InitialPlayerElo : 0;
        _repository.Add(user);
        return user;
    }

    public User Register(User user)
    {
        EnsureUnique(user);
        _repository.Add(user);
        return user;
    }

    public User Update(User currentAdmin, int targetUserId, UserUpdate changes)
    {
        var target = GetById(targetUserId);
        if (currentAdmin.Id == target.Id)
        {
            throw new SelfModificationException("No puede modificarse a sí mismo.");
        }

        // Validar el estado completo fuera de la referencia compartida antes de modificarla.
        var candidate = new User(changes.Name, changes.LastName, changes.Email, changes.Nickname,
            changes.Password ?? target.Password, changes.BirthDate, changes.Role);
        EnsureUnique(candidate, target.Id);
        if (candidate.Role != target.Role)
        {
            EnsureNoActiveTournamentCommitments(target.Id);
        }

        target.Name = candidate.Name;
        target.LastName = candidate.LastName;
        target.Email = candidate.Email;
        target.Nickname = candidate.Nickname;
        target.Password = candidate.Password;
        target.BirthDate = candidate.BirthDate;
        target.Role = candidate.Role;
        _repository.Update(target);
        return target;
    }

    public void Delete(User currentAdmin, int targetUserId)
    {
        var target = GetById(targetUserId);
        if (currentAdmin.Id == target.Id)
        {
            throw new SelfDeletionException("No puede eliminarse a sí mismo.");
        }

        if (battles.HasUnresolvedBattles(target.Id))
        {
            throw new UserHasUnresolvedBattlesException("No se puede eliminar el usuario porque tiene batallas sin resolver.");
        }

        EnsureNoActiveTournamentCommitments(target.Id);

        _repository.Remove(target);
        sessions.RemoveByUserId(target.Id);
    }

    private void EnsureNoActiveTournamentCommitments(int userId)
    {
        var activeTournaments = tournaments.GetAll()
            .Where(t => t.Status is not TournamentStatus.Finished and not TournamentStatus.Cancelled)
            .ToList();
        if (activeTournaments.Any(t => t.OrganizerId == userId))
        {
            throw new UserOrganizesActiveTournamentException(
                "El usuario organiza un torneo no finalizado ni cancelado.");
        }

        if (activeTournaments.Any(t => t.Registrations.Any(r =>
            r.Player.Id == userId && r.Status == RegistrationStatus.Accepted)))
        {
            throw new UserHasActiveRegistrationException(
                "El usuario tiene una inscripción aceptada en un torneo no finalizado ni cancelado.");
        }
    }

    public User GetById(int id) =>
        _repository.GetById(id) ?? throw new UserNotFoundException($"No existe un usuario con id {id}.");

    public IEnumerable<User> GetAll(UserFilter filter) => _repository.GetAll(MatchesFilter(filter));

    private static Expression<Func<User, bool>> MatchesFilter(UserFilter filter) => user =>
        (filter.Name == null || user.Name.Contains(filter.Name, StringComparison.OrdinalIgnoreCase)) &&
        (filter.LastName == null || user.LastName.Contains(filter.LastName, StringComparison.OrdinalIgnoreCase)) &&
        (filter.Nickname == null || user.Nickname.Contains(filter.Nickname, StringComparison.OrdinalIgnoreCase));

    private void EnsureUnique(User user, int? excludeUserId = null)
    {
        if (_repository.ExistsByEmail(user.Email, excludeUserId))
        {
            throw new EmailAlreadyInUseException("El email ya está en uso.");
        }

        if (_repository.ExistsByNickname(user.Nickname, excludeUserId))
        {
            throw new NicknameAlreadyInUseException("El nickname ya está en uso.");
        }
    }
}
