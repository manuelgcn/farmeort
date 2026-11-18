using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface ITournamentService
{
    Tournament Create(Tournament tournament, User actor);

    Tournament Update(int id, Tournament changes, User actor);

    // El motivo solo se usa al suspender.
    Tournament SetStatus(int id, TournamentStatus status, User actor, string? reason = null);

    Tournament GetById(int id);

    IEnumerable<TournamentSummary> GetAll(TournamentFilter filter, User? viewer);

    TournamentDetail GetDetail(int id, User? viewer);

    IEnumerable<Skill> SetMandatorySkills(int id, List<int> skillIds, User organizer);
}