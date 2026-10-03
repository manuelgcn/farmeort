using FarmeORT.Domain;

namespace FarmeORT.Models.Tournaments;

public sealed record TournamentRequest(
    string? Code,
    string? Name,
    string? Description,
    DateOnly? StartDate,
    DateOnly? EndDate,
    int? Capacity,
    int? OrganizerId)
{
    // Los campos faltantes llegan al dominio tal cual para que Tournament los rechace con su propio mensaje.
    public Tournament ToEntity()
    {
        var tournament = new Tournament
        {
            Code = Code!,
            Name = Name!,
            Description = Description!,
            Capacity = Capacity.GetValueOrDefault(),
            OrganizerId = OrganizerId.GetValueOrDefault(),
        };
        tournament.SetDates(StartDate.GetValueOrDefault(), EndDate.GetValueOrDefault());

        return tournament;
    }
}