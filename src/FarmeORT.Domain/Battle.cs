using FarmeORT.Exceptions;

namespace FarmeORT.Domain;

public sealed class Battle
{
    private const int TotalTurns = 8;

    private readonly List<BattleTurn> turns = [];

    public int Id { get; set; }
    public BattleStatus Status { get; private set; } = BattleStatus.Pending;
    public IReadOnlyList<BattleParticipant> Participants { get; }
    public BattleParticipant CurrentParticipant { get; private set; }
    public IReadOnlyList<BattleTurn> Turns => turns.AsReadOnly();

    public Battle(Registration first, Registration second, bool firstPlaysFirst)
    {
        Participants = new List<BattleParticipant>
        {
            new(first, firstPlaysFirst),
            new(second, !firstPlaysFirst),
        }.AsReadOnly();
        if (first.Player.Id == second.Player.Id)
        {
            throw new ValidationException("Una batalla requiere dos jugadores distintos.");
        }

        CurrentParticipant = Participants[firstPlaysFirst ? 0 : 1];
    }

    public BattleTurn Cast(int playerId, int skillId, IEnumerable<Skill> repertoire, IEnumerable<int> mandatorySkillIds)
    {
        if (Status != BattleStatus.Pending)
        {
            throw new BattleNotPendingException($"Solo se puede lanzar en una batalla Pendiente; la batalla {Id} está {Status}.");
        }

        if (Participants.All(participant => participant.Registration.Player.Id != playerId))
        {
            throw new NotBattleParticipantException($"El jugador {playerId} no participa de la batalla {Id}.");
        }

        if (CurrentParticipant.Registration.Player.Id != playerId)
        {
            throw new NotYourTurnException($"No es el turno del jugador {playerId} en la batalla {Id}.");
        }

        var skill = repertoire.SingleOrDefault(skill => skill.Id == skillId)
            ?? throw new SkillNotInRepertoireException(
                $"La skill {skillId} no está declarada en el repertorio del jugador {playerId}.");

        if (turns.Any(turn => turn.Player.Id == playerId && turn.Skill.Id == skillId))
        {
            throw new SkillAlreadyUsedInBattleException($"El jugador {playerId} ya lanzó la skill {skillId} en esta batalla.");
        }

        var turn = new BattleTurn(turns.Count + 1, CurrentParticipant.Registration.Player, skill);
        turns.Add(turn);
        CurrentParticipant = Participants.Single(participant => participant != CurrentParticipant);
        if (turns.Count == TotalTurns)
        {
            Status = BattleStatus.InArbitration;
        }

        return turn;
    }
}