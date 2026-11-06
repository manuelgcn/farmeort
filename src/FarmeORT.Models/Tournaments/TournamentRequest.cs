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
    int? OrganizerId,
    int? EloRuleId)
{
    // Los campos faltantes llegan al dominio tal cual para que Tournament los rechace con su propio mensaje.
    public Tournament ToEntity()
    {
        if (EloRuleId is null or <= 0)
        {
            throw new ValidationException("La regla de ELO del torneo es requerida y debe tener un id positivo: eloRuleId.");
        }

        if (OrganizerId is null)
        {
            throw new ValidationException("El organizador del torneo es requerido: organizerId.");
        }

        var tournament = new Tournament
        {
            Code = Code!,
            Name = Name!,
            Description = Description!,
            Capacity = Capacity.GetValueOrDefault(),
            OrganizerId = OrganizerId.Value,
            EloRuleId = EloRuleId.Value,
        };
        if (StartDate is null || EndDate is null)
        {
            throw new ValidationException("Las fechas de inicio y de fin del torneo son requeridas.");
        }

        tournament.SetDates(StartDate.Value, EndDate.Value);

        return tournament;
    }
}
