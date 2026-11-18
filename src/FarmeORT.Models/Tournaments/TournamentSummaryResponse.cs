using System.Text.Json.Serialization;

using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.EloRules;

namespace FarmeORT.Models.Tournaments;

public sealed record TournamentSummaryResponse(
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
    EloRuleResponse EloRule)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? SuspensionReason { get; init; }

    public static TournamentSummaryResponse FromEntity(TournamentSummary summary) => new(
        summary.Tournament.Id,
        summary.Tournament.Code,
        summary.Tournament.Name,
        summary.Tournament.Description,
        summary.Tournament.Status,
        summary.Tournament.StartDate,
        summary.Tournament.EndDate,
        summary.Tournament.Capacity,
        summary.Tournament.Registrations.Count(registration => registration.Status == RegistrationStatus.Accepted),
        summary.Organizer.Id,
        $"{summary.Organizer.Name} {summary.Organizer.LastName}",
        EloRuleResponse.FromEntity(summary.Tournament.EloRule))
    {
        SuspensionReason = summary.Tournament.SuspensionReason,
    };
}