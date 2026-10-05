using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface ITournamentService
{
    Tournament Create(Tournament tournament);

    Tournament Update(int id, Tournament changes);

    Tournament SetStatus(int id, TournamentStatus status);

    Tournament SetStatus(int id, TournamentStatus status, User actor);

    Tournament GetById(int id);

    IEnumerable<TournamentSummary> GetAll(TournamentFilter filter, User? viewer);

    TournamentDetail GetDetail(int id, User? viewer);

    IEnumerable<Skill> SetMandatorySkills(int id, List<int> skillIds, User organizer);

    IEnumerable<Skill> GetMandatorySkills(int id);
}
