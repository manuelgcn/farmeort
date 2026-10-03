using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface ITournamentService
{
    Tournament Create(Tournament tournament);

    Tournament GetById(int id);
}