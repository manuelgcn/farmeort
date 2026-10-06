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
            ? GetTournament(tournamentId.Value).Registrations.Select(registration => registration.Player.Id).ToHashSet()
            : null;

        return users.GetAll(user => user.Role == Role.Player &&
                (registeredPlayerIds == null || registeredPlayerIds.Contains(user.Id)))
            .OrderByDescending(user => user.Elo)
            .ThenBy(user => user.Id)
            .Take(top)
            .Select((player, index) =>
            {
                var playerStatistics = statistics.GetByPlayerId(player.Id);
                return new RankingEntry(index + 1, player.Nickname, player.Elo,
                    playerStatistics.BattlesWon, playerStatistics.BattlesLost);
            }).ToList();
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
