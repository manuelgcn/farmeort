using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class RoundService(
    ITournamentRepository tournaments,
    IPairingStrategy pairing,
    IBattleFactory factory) : IRoundService
{
    public Round Generate(int tournamentId, int organizerId)
    {
        var tournament = tournaments.GetById(tournamentId)
            ?? throw new TournamentNotFoundException($"No existe un torneo con id {tournamentId}.");

        EnsureOrganizer(tournament, organizerId);
        EnsureSubsequentRoundState(tournament);
        var isFirstRound = tournament.GetRounds().Count == 0;
        if (isFirstRound)
        {
            tournament.EnsureIsOpen();
            EnsureCapacityFilled(tournament);
        }

        var accepted = tournament.Registrations.Where(r => r.Status == RegistrationStatus.Accepted).ToList();
        EnsureNoUnresolvedBattles(tournament);
        var battles = pairing.Pair(accepted)
            .Select(pair => factory.Create(pair.First, pair.Second)).ToList();
        EnsureUniqueParticipants(battles);
        var round = tournament.AddRound(battles);
        if (isFirstRound)
        {
            tournament.Start();
        }

        tournaments.Update(tournament);

        return round;
    }

    public void Finish(int tournamentId, int organizerId)
    {
        var tournament = tournaments.GetById(tournamentId)
            ?? throw new TournamentNotFoundException($"No existe un torneo con id {tournamentId}.");

        EnsureOrganizer(tournament, organizerId);
        tournament.Finish();
        tournaments.Update(tournament);
    }

    public IReadOnlyList<Round> GetAll(int tournamentId) =>
        (tournaments.GetById(tournamentId)
            ?? throw new TournamentNotFoundException($"No existe un torneo con id {tournamentId}.")).GetRounds();

    private static void EnsureUniqueParticipants(IEnumerable<Battle> battles)
    {
        var playerIds = battles.SelectMany(battle => battle.Participants)
            .Select(participant => participant.Registration.Player.Id).ToList();
        if (playerIds.Distinct().Count() != playerIds.Count)
        {
            throw new RoundParticipantRepeatedException("Un jugador no puede participar en más de una batalla de la ronda.");
        }
    }

    private static void EnsureNoUnresolvedBattles(Tournament tournament)
    {
        if (tournament.GetRounds().SelectMany(round => round.Battles)
            .Any(battle => battle.Status is BattleStatus.Pending or BattleStatus.InArbitration))
        {
            throw new TournamentHasUnresolvedBattlesException("No se puede generar una ronda mientras existan batallas sin resolver.");
        }
    }

    private static void EnsureSubsequentRoundState(Tournament tournament)
    {
        if (tournament.GetRounds().Count > 0 && tournament.Status != TournamentStatus.InProgress)
        {
            throw new TournamentNotInProgressException("Solo se puede generar otra ronda de un torneo En curso.");
        }
    }

    private static void EnsureCapacityFilled(Tournament tournament)
    {
        if (tournament.Registrations.Count(r => r.Status == RegistrationStatus.Accepted) != tournament.Capacity)
        {
            throw new TournamentCapacityNotFilledException("Las inscripciones Aceptadas deben completar el cupo del torneo.");
        }
    }

    private static void EnsureOrganizer(Tournament tournament, int organizerId)
    {
        if (tournament.OrganizerId != organizerId)
        {
            throw new NotTournamentOrganizerException("Solo el organizador del torneo puede realizar esta operación.");
        }
    }
}
