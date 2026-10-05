using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class RegistrationService(
    ITournamentRepository tournaments,
    IPlayerSkillRepository repertoire) : IRegistrationService
{
    public Registration Register(int tournamentId, User player)
    {
        var tournament = tournaments.GetById(tournamentId)!;
        var declaredSkillIds = repertoire.GetAllByPlayerId(player.Id).Select(declaration => declaration.Skill.Id);

        var registration = tournament.Register(player, declaredSkillIds);
        tournaments.Update(tournament);

        return registration;
    }
}
