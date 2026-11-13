using System.Linq.Expressions;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;

namespace FarmeORT.DataAccess;

// La API usa TournamentRepository (EF Core); este reemplaza a ese en los tests de integración (InMemoryApiFactory).
public sealed class InMemoryTournamentRepository : ITournamentRepository
{
    private readonly List<Tournament> tournaments = [];
    private int lastAssignedId;
    private int lastAssignedRegistrationId;
    private int lastAssignedRoundId;
    private int lastAssignedBattleId;

    public Tournament Add(Tournament tournament)
    {
        tournament.Id = ++lastAssignedId;
        tournaments.Add(tournament);
        Update(tournament);

        return tournament;
    }

    public Tournament? GetById(int id) => tournaments.FirstOrDefault(tournament => tournament.Id == id);

    public Tournament? GetByBattleId(int battleId) => tournaments.FirstOrDefault(tournament =>
        tournament.GetRounds().SelectMany(round => round.Battles).Any(battle => battle.Id == battleId));

    public IEnumerable<Tournament> GetAll() => tournaments.ToList();

    public IEnumerable<Tournament> GetAll(Expression<Func<Tournament, bool>> predicate) =>
        tournaments.AsQueryable().Where(predicate).ToList();

    public IReadOnlyList<TurnBattleData> GetTurnBattles(int playerId) =>
        (from tournament in tournaments
         where tournament.Status == TournamentStatus.InProgress
         from round in tournament.GetRounds()
         from battle in round.Battles
         where battle.Status == BattleStatus.Pending && battle.CurrentParticipant.Registration.Player.Id == playerId
         let opponent = battle.Participants.Single(participant => participant.Registration.Player.Id != playerId)
         orderby tournament.Id, round.Number, battle.Id
         select new TurnBattleData(battle.Id, tournament.Id, tournament.Name, round.Number,
             opponent.Registration.Player.Id, opponent.Registration.Player.Nickname)).ToList();

    public void Update(Tournament tournament)
    {
        // La lista guarda la misma referencia que se modificó: solo falta numerar las inscripciones nuevas,
        // como hará la identity de EF Core.
        foreach (var registration in tournament.Registrations.Where(registration => registration.Id == 0))
        {
            registration.Id = ++lastAssignedRegistrationId;
        }

        var storedRounds = tournaments.Append(tournament).SelectMany(stored => stored.GetRounds()).ToList();
        lastAssignedRoundId = Math.Max(lastAssignedRoundId, storedRounds.Select(round => round.Id).DefaultIfEmpty().Max());
        lastAssignedBattleId = Math.Max(lastAssignedBattleId,
            storedRounds.SelectMany(round => round.Battles).Select(battle => battle.Id).DefaultIfEmpty().Max());

        foreach (var round in tournament.GetRounds())
        {
            if (round.Id == 0)
            {
                round.Id = ++lastAssignedRoundId;
            }

            foreach (var battle in round.Battles.Where(battle => battle.Id == 0))
            {
                battle.Id = ++lastAssignedBattleId;
            }
        }
    }

    public bool ExistsByCode(string code, int? excludeTournamentId = null) =>
        tournaments.Any(tournament =>
            tournament.Id != excludeTournamentId && tournament.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
}
