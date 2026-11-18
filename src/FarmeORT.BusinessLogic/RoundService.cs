using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class RoundService(
    ITournamentRepository tournaments,
    IPairingStrategy pairing,
    IBattleFactory factory,
    ITransactionRunner transactions,
    IAuditLogger auditLogger) : IRoundService
{
    public Round Generate(int tournamentId, User actor)
    {
        // Se conserva la versión leída: el guardado valida su token de concurrencia.
        var tournament = GetTournament(tournamentId);

        return transactions.Execute(() =>
        {
            tournament.EnsureOrganizedBy(actor.Id);
            EnsureSubsequentRoundState(tournament);
            var before = tournament.Status;
            var battles = CreateBattles(tournament);
            var round = tournament.GetRounds().Count == 0
                ? tournament.Start(battles)
                : tournament.AddRound(battles);
            tournaments.Update(tournament);
            if (before == TournamentStatus.Open && tournament.Status == TournamentStatus.InProgress)
            {
                auditLogger.Record(AuditEntityType.Tournament, tournament.Id,
                    TournamentAuditDescription.StatusChange(before, tournament.Status), actor);
            }

            return round;
        });
    }

    private Tournament GetTournament(int tournamentId)
    {
        var tournament = tournaments.GetById(tournamentId)
                         ?? throw new TournamentNotFoundException($"No existe un torneo con id {tournamentId}.");
        return tournament;
    }

    private IEnumerable<Battle> CreateBattles(Tournament tournament)
    {
        if (tournament.HasUnresolvedBattles)
        {
            throw new TournamentHasUnresolvedBattlesException("No se puede generar una ronda mientras existan batallas sin resolver.");
        }

        var accepted = tournament.Registrations.Where(r => r.Status == RegistrationStatus.Accepted).ToList();
        if (accepted.Count < 2)
        {
            throw new NotEnoughRoundParticipantsException("Se necesitan al menos dos inscripciones Aceptadas para generar una ronda.");
        }

        foreach (var pair in pairing.Pair(accepted))
        {
            yield return factory.Create(pair.First, pair.Second);
        }
    }
    private static void EnsureSubsequentRoundState(Tournament tournament)
    {
        if (tournament.GetRounds().Count > 0 && tournament.Status != TournamentStatus.InProgress)
        {
            throw new TournamentNotInProgressException("Solo se puede generar otra ronda de un torneo En curso.");
        }
    }
}