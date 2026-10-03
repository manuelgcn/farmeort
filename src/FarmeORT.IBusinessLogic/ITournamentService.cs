using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface ITournamentService
{
    Tournament Create(Tournament tournament);

    Tournament Update(int id, Tournament changes);

    Tournament GetById(int id);
}