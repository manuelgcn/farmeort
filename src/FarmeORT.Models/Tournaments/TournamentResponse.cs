using FarmeORT.Domain;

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
    TournamentStatus Status)
{
    public static TournamentResponse FromEntity(Tournament tournament) => new(
        tournament.Id,
        tournament.Code,
        tournament.Name,
        tournament.Description,
        tournament.StartDate,
        tournament.EndDate,
        tournament.Capacity,
        tournament.OrganizerId,
        tournament.Status);
}