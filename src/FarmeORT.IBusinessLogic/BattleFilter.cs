using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public sealed record BattleFilter(
    int? TournamentId = null,
    BattleStatus? Status = null,
    int? Round = null,
    int? PlayerId = null);
