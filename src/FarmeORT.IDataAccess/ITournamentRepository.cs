using FarmeORT.Domain;

namespace FarmeORT.IDataAccess;

public interface ITournamentRepository
{
    Tournament Add(Tournament tournament);
}