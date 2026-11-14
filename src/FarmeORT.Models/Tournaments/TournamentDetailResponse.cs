using System.Text.Json.Serialization;

using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.EloRules;
using FarmeORT.Models.Rounds;
using FarmeORT.Models.Skills;

namespace FarmeORT.Models.Tournaments;

public sealed record TournamentDetailResponse(
    int Id,
    string Code,
    string Name,
    string Description,
    TournamentStatus Status,
    DateOnly StartDate,
    DateOnly EndDate,
    int Capacity,
    int AcceptedRegistrations,
    int OrganizerId,
    string OrganizerName,
    IReadOnlyList<SkillResponse> MandatorySkills,
    IReadOnlyList<TournamentPlayerResponse> Players,
    IReadOnlyList<RoundResponse> Rounds,
    EloRuleResponse EloRule)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? SuspensionReason { get; init; }

    public static TournamentDetailResponse FromEntity(TournamentDetail detail)
    {
        var summary = TournamentSummaryResponse.FromEntity(new TournamentSummary(detail.Tournament, detail.Organizer));

        return new TournamentDetailResponse(
            summary.Id,
            summary.Code,
            summary.Name,
            summary.Description,
            summary.Status,
            summary.StartDate,
            summary.EndDate,
            summary.Capacity,
            summary.AcceptedRegistrations,
            summary.OrganizerId,
            summary.OrganizerName,
            detail.MandatorySkills.Select(SkillResponse.FromEntity).ToList(),
            detail.Players.Select(TournamentPlayerResponse.FromEntity).ToList(),
            detail.Tournament.GetRounds().Select(RoundResponse.FromEntity).ToList(),
            summary.EloRule)
        {
            SuspensionReason = summary.SuspensionReason,
        };
    }
}