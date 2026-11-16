using System.Linq.Expressions;

using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IDataAccess;

using Microsoft.EntityFrameworkCore;

namespace FarmeORT.DataAccess;

public sealed class TournamentRepository(FarmeORTContext context) : ITournamentRepository
{
    public Tournament Add(Tournament tournament)
    {
        context.Tournaments.Add(tournament);
        SaveChanges(tournament);
        return tournament;
    }

    public Tournament? GetById(int id) => WithAggregate().FirstOrDefault(tournament => tournament.Id == id);

    public Tournament? GetByBattleId(int battleId) => WithAggregate().FirstOrDefault(tournament =>
        EF.Property<List<Round>>(tournament, FarmeORTContext.RoundsField)
            .Any(round => round.Battles.Any(battle => battle.Id == battleId)));

    public IEnumerable<Tournament> GetAll() => WithAggregate().ToList();

    public IEnumerable<Tournament> GetAll(Expression<Func<Tournament, bool>> predicate) =>
        WithAggregate().Where(predicate).ToList();

    // Proyección de lectura: el turno equivale a CurrentParticipant sin materializar el historial.
    public IReadOnlyList<TurnBattleData> GetTurnBattles(int playerId) =>
        (from tournament in context.Tournaments
         where tournament.Status == TournamentStatus.InProgress
         from round in EF.Property<List<Round>>(tournament, FarmeORTContext.RoundsField)
         from battle in round.Battles
         where battle.Status == BattleStatus.Pending && battle.Participants.Any(participant =>
             participant.Registration.Player.Id == playerId &&
             participant.PlaysFirst == (battle.Turns.Count % 2 == 0))
         from opponent in battle.Participants
         where opponent.Registration.Player.Id != playerId
         orderby tournament.Id, round.Number, battle.Id
         select new TurnBattleData(battle.Id, tournament.Id, tournament.Name, round.Number,
             opponent.Registration.Player.Id, opponent.Registration.Player.Nickname)).ToList();

    public void Update(Tournament tournament)
    {
        var trackedUsers = context.ChangeTracker.Entries<User>().Select(entry => entry.Entity).ToHashSet();
        context.Tournaments.Update(tournament);
        // La regla es compartida: guardar el torneo no debe reescribir una versión desactualizada.
        if (tournament.EloRule is not null)
        {
            context.Entry(tournament.EloRule).State = EntityState.Unchanged;
        }

        // Los usuarios existentes adjuntados por el grafo son referencias, no modificaciones del torneo.
        foreach (var entry in context.ChangeTracker.Entries<User>()
                     .Where(entry => entry.State == EntityState.Modified && !trackedUsers.Contains(entry.Entity)))
        {
            entry.State = EntityState.Unchanged;
        }

        // Adjuntar primero conserva el token original incluso si el agregado estaba desconectado.
        tournament.ConcurrencyToken = Guid.NewGuid();
        SaveChanges(tournament);
    }

    public bool ExistsByCode(string code, int? excludeTournamentId = null)
    {
        var normalizedCode = code.ToUpperInvariant();
        return context.Tournaments.Any(tournament =>
            tournament.Id != excludeTournamentId && tournament.Code.ToUpper() == normalizedCode);
    }

    // Dos pedidos simultáneos pueden pasar el chequeo del servicio; el índice único rechaza al segundo.
    // Los conflictos de versión no llegan acá: el contexto ya los tradujo a ConcurrentModificationException.
    private void SaveChanges(Tournament tournament)
    {
        try
        {
            context.SaveChanges();
        }
        catch (DbUpdateException) when (ExistsByCode(tournament.Code, tournament.Id))
        {
            throw new TournamentCodeAlreadyExistsException($"Ya existe un torneo con el código '{tournament.Code}'.");
        }
    }

    // Los turnos se ordenan al cargarlos: la base no garantiza el orden en que se insertaron.
    // AsSplitQuery: en una sola consulta, inscripciones × batallas y participantes × turnos se multiplican entre sí.
    private IQueryable<Tournament> WithAggregate() => context.Tournaments
        .AsSplitQuery()
        .Include(tournament => tournament.EloRule)
        .Include(tournament => tournament.Registrations).ThenInclude(registration => registration.Player)
        .Include(tournament => EF.Property<List<Round>>(tournament, FarmeORTContext.RoundsField))
            .ThenInclude(round => round.Battles).ThenInclude(battle => battle.Participants)
            .ThenInclude(participant => participant.Registration)
        .Include(tournament => EF.Property<List<Round>>(tournament, FarmeORTContext.RoundsField))
            .ThenInclude(round => round.Battles).ThenInclude(battle => battle.Turns.OrderBy(turn => turn.Number))
            .ThenInclude(turn => turn.Player)
        .Include(tournament => EF.Property<List<Round>>(tournament, FarmeORTContext.RoundsField))
            .ThenInclude(round => round.Battles).ThenInclude(battle => battle.Turns.OrderBy(turn => turn.Number))
            .ThenInclude(turn => turn.Skill);
}