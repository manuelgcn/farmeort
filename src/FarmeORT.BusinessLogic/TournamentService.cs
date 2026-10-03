using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class TournamentService(ITournamentRepository tournaments, IUserRepository users) : ITournamentService
{
    public Tournament Create(Tournament tournament) => tournaments.Add(tournament);
}