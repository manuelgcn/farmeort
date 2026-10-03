using FarmeORT.Domain;
using FarmeORT.Exceptions;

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
        if (StartDate is null || EndDate is null)
        {
            throw new ValidationException("Las fechas de inicio y de fin del torneo son requeridas.");
        }

        tournament.SetDates(StartDate.Value, EndDate.Value);

        return tournament;
    }
}