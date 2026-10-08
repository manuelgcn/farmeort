using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class RankingService(
    IUserRepository users,
    ITournamentRepository tournaments,
    IRankingStatisticsProvider statistics) : IRankingService
{
    public IReadOnlyList<RankingEntry> GetRanking(int top = 10, int? tournamentId = null)
    {
        EnsureValidTop(top);

        var registeredPlayerIds = tournamentId.HasValue
            ? GetTournament(tournamentId.Value).Registrations
                .Where(registration => registration.Status != RegistrationStatus.Cancelled)
                .Select(registration => registration.Player.Id).ToHashSet()
            : null;

        var players = users.GetAll(user => user.Role == Role.Player &&
                (registeredPlayerIds == null || registeredPlayerIds.Contains(user.Id)))
            .OrderByDescending(user => user.Elo)
            .ThenBy(user => user.Id)
            .Take(top)
            .ToList();
        if (players.Count == 0)
        {
            return [];
        }

        var playerStatistics = statistics.GetByPlayerIds(players.Select(player => player.Id).ToList());
        return players.Select((player, index) => new RankingEntry(index + 1, player.Nickname, player.Elo,
            playerStatistics[player.Id].BattlesWon, playerStatistics[player.Id].BattlesLost)).ToList();
    }

    private Tournament GetTournament(int id) =>
        tournaments.GetById(id) ?? throw new TournamentNotFoundException($"No existe un torneo con id {id}.");

    private static void EnsureValidTop(int top)
    {
        if (top <= 0)
        {
            throw new ValidationException("El top debe ser mayor que cero.");
        }
    }
}