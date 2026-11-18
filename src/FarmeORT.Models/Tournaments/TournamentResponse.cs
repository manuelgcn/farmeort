using System.Text.Json.Serialization;

using FarmeORT.Domain;
using FarmeORT.Models.EloRules;

namespace FarmeORT.Models.Tournaments;

public sealed record TournamentResponse(
    int Id,
    string Code,
    string Name,
    string Description,
    DateOnly StartDate,
    DateOnly EndDate,
    int Capacity,
    int OrganizerId,
    TournamentStatus Status,
    EloRuleResponse EloRule)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ChampionResponse? Champion { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? SuspensionReason { get; init; }

    public static TournamentResponse FromEntity(Tournament tournament) => new(
        tournament.Id,
        tournament.Code,
        tournament.Name,
        tournament.Description,
        tournament.StartDate,
        tournament.EndDate,
        tournament.Capacity,
        tournament.OrganizerId,
        tournament.Status,
        EloRuleResponse.FromEntity(tournament.EloRule))
    {
        Champion = tournament.ChampionId is int championId
            ? new ChampionResponse(championId, tournament.Registrations.First(r => r.Player.Id == championId).Player.Nickname)
            : null,
        SuspensionReason = tournament.SuspensionReason,
    };
}