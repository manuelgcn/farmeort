using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class PlayerSkillService(
    ISkillRepository skills,
    IPlayerSkillRepository repertoire,
    ITournamentRepository tournaments) : IPlayerSkillService
{
    public PlayerSkill Add(User currentPlayer, int skillId, int level, DateTime declarationDate)
    {
        var skill = skills.GetById(skillId) ?? throw new SkillNotFoundException($"No existe una skill con id {skillId}.");
        var declaration = new PlayerSkill(currentPlayer, skill, level, declarationDate);

        if (repertoire.GetByPlayerAndSkill(currentPlayer.Id, skillId) is not null)
        {
            throw new PlayerSkillAlreadyDeclaredException("La skill ya está declarada en el repertorio del jugador.");
        }

        return repertoire.Add(declaration);
    }

    public IEnumerable<PlayerSkill> GetAll(User currentPlayer) => repertoire.GetAllByPlayerId(currentPlayer.Id);

    public void Remove(User currentPlayer, int skillId)
    {
        var declaration = repertoire.GetByPlayerAndSkill(currentPlayer.Id, skillId)
            ?? throw new PlayerSkillNotFoundException("La skill no está declarada en el repertorio del jugador.");

        EnsureRemovalIsAllowed(currentPlayer, skillId);

        repertoire.Remove(declaration);
    }

    private void EnsureRemovalIsAllowed(User currentPlayer, int skillId)
    {
        var blocked = tournaments.GetAll().Any(t =>
            t.Status is not TournamentStatus.Finished and not TournamentStatus.Cancelled
            && t.RequiredSkillIds.Contains(skillId)
            && t.Registrations.Any(r =>
                r.Player.Id == currentPlayer.Id && r.Status == RegistrationStatus.Accepted));

        if (blocked)
        {
            throw new PlayerSkillRemovalBlockedException(
                "No se puede quitar la skill: es obligatoria en un torneo no finalizado ni cancelado en el que el jugador tiene una inscripción aceptada.");
        }
    }
}
