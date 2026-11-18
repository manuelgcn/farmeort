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
    private readonly IPasswordHasher passwordHasher;

    public UserService(IUserRepository repository, IBattleRepository battles, ITournamentRepository tournaments,
        ISessionRepository sessions, IPasswordHasher passwordHasher)
    {
        _repository = repository;
        this.battles = battles;
        this.tournaments = tournaments;
        this.sessions = sessions;
        this.passwordHasher = passwordHasher;
    }

    public User Create(UserCreation input)
    {
        PasswordPolicy.Validate(input.Password);
        var user = new User(input.Name, input.LastName, input.Email, input.Nickname,
            passwordHasher.Hash(input.Password), input.BirthDate, input.Role);
        EnsureUnique(user);
        user.Elo = User.InitialElo;
        _repository.Add(user);
        return user;
    }

    public User Register(UserCreation input) => Create(input with { Role = Role.Player });

    public User Update(User currentAdmin, int targetUserId, UserUpdate changes)
    {
        var target = GetById(targetUserId);
        if (currentAdmin.Id == target.Id)
        {
            throw new SelfModificationException("No puede modificarse a sí mismo.");
        }

        if (changes.Password is not null)
        {
            PasswordPolicy.Validate(changes.Password);
        }

        // Validar el estado completo fuera de la referencia compartida antes de modificarla.
        var candidate = new User(changes.Name, changes.LastName, changes.Email, changes.Nickname,
            target.PasswordHash, changes.BirthDate, changes.Role);
        EnsureUnique(candidate, target.Id);
        if (candidate.Role != target.Role)
        {
            EnsureNoActiveTournamentCommitments(target.Id);
        }

        if (changes.Password is not null)
        {
            candidate.PasswordHash = passwordHasher.Hash(changes.Password);
        }

        target.Name = candidate.Name;
        target.LastName = candidate.LastName;
        target.Email = candidate.Email;
        target.Nickname = candidate.Nickname;
        target.PasswordHash = candidate.PasswordHash;
        target.BirthDate = candidate.BirthDate;
        target.Role = candidate.Role;
        _repository.Update(target);
        if (changes.Password is not null)
        {
            sessions.RemoveByUserId(target.Id);
        }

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
        (filter.Name == null || user.Name.ToUpper().Contains(filter.Name.ToUpper())) &&
        (filter.LastName == null || user.LastName.ToUpper().Contains(filter.LastName.ToUpper())) &&
        (filter.Nickname == null || user.Nickname.ToUpper().Contains(filter.Nickname.ToUpper()));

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