using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface ITournamentService
{
    Tournament Create(Tournament tournament);

    Tournament Update(int id, Tournament changes);

    Tournament SetStatus(int id, TournamentStatus status);

    Tournament GetById(int id);
}