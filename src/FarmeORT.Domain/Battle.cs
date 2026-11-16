using FarmeORT.Exceptions;

namespace FarmeORT.Domain;

public sealed class Battle
{
    private const int TotalTurns = 8;
    private const int TurnsPerPlayer = TotalTurns / 2;
    private const int MinimumCommentLength = 10;
    private const int MaximumCommentLength = 500;

    private readonly List<BattleParticipant> participants = [];
    private readonly List<BattleTurn> turns = [];

    // Para EF Core, que no puede pasar las inscripciones por constructor.
    private Battle()
    {
    }

    public int Id { get; set; }
    public BattleStatus Status { get; private set; } = BattleStatus.Pending;
    public IReadOnlyList<BattleParticipant> Participants => participants.AsReadOnly();

    // Los turnos alternan desde quien abre: el turno se deriva de cuántos se lanzaron, sin guardarlo aparte.
    public BattleParticipant CurrentParticipant =>
        participants.Single(participant => participant.PlaysFirst == (turns.Count % 2 == 0));

    public IReadOnlyList<BattleTurn> Turns => turns.AsReadOnly();
    public BattleParticipant? Winner { get; private set; }
    public string? VerdictComment { get; private set; }
    public DateTime? FinishedAt { get; private set; }

    public Battle(Registration first, Registration second, bool firstPlaysFirst)
    {
        participants.Add(new BattleParticipant(first, firstPlaysFirst));
        participants.Add(new BattleParticipant(second, !firstPlaysFirst));
        if (first.Player.Id == second.Player.Id)
        {
            throw new ValidationException("Una batalla requiere dos jugadores distintos.");
        }
    }

    // Público para que BattleService valide participación y turno antes de la suspensión; Cast lo repite para que la batalla nunca acepte un turno inválido, la llame quien la llame.
    public void EnsureCanBeCastBy(int playerId) => EnsureIsTurnOf(playerId);

    public BattleTurn Cast(int playerId, int skillId, IEnumerable<Skill> repertoire, IEnumerable<int> mandatorySkillIds)
    {
        EnsureCanBeCastBy(playerId);
        var skill = repertoire.SingleOrDefault(skill => skill.Id == skillId)
            ?? throw new SkillNotInRepertoireException(
                $"La skill {skillId} no está declarada en el repertorio del jugador {playerId}.");
        EnsureSkillCanBeCast(playerId, skillId, mandatorySkillIds);

        var turn = new BattleTurn(turns.Count + 1, CurrentParticipant.Registration.Player, skill);
        turns.Add(turn);
        if (turns.Count == TotalTurns)
        {
            Status = BattleStatus.InArbitration;
        }

        return turn;
    }

    // El dominio recibe el cálculo como función porque IEloCalculator vive en IBusinessLogic.
    public void Resolve(int winnerId, string? comment, int kFactor,
        Func<int, int, int, (int WinnerElo, int LoserElo)> calculateElo)
    {
        EnsureIsResolvable();
        var validComment = ValidVerdictComment(comment);
        var winner = ParticipantOf(winnerId);
        var loser = Participants.Single(participant => participant != winner);

        var (winnerElo, loserElo) = calculateElo(winner.Registration.Player.Elo, loser.Registration.Player.Elo, kFactor);
        winner.UpdateElo(winnerElo);
        loser.UpdateElo(loserElo);
        loser.Registration.Eliminate();

        Winner = winner;
        VerdictComment = validComment;
        FinishedAt = DateTime.UtcNow;
        Status = BattleStatus.Finished;
    }

    // Solo la cancelación del torneo cancela una batalla (2.3).
    internal void Cancel() => Status = BattleStatus.Cancelled;

    private void EnsureIsResolvable()
    {
        if (Status is BattleStatus.Finished or BattleStatus.Cancelled)
        {
            throw new BattleNotResolvableException(
                $"Solo se puede fallar una batalla Pendiente o En arbitraje; la batalla {Id} está {Status}.");
        }
    }

    private static string ValidVerdictComment(string? comment)
    {
        var trimmedComment = comment?.Trim();
        if (trimmedComment is null || trimmedComment.Length < MinimumCommentLength ||
            trimmedComment.Length > MaximumCommentLength)
        {
            throw new ValidationException(
                $"El comentario del fallo debe tener entre {MinimumCommentLength} y {MaximumCommentLength} caracteres.");
        }

        return trimmedComment;
    }

    private BattleParticipant ParticipantOf(int winnerId) =>
        Participants.SingleOrDefault(participant => participant.Registration.Player.Id == winnerId)
        ?? throw new WinnerNotAParticipantException($"El jugador {winnerId} no participa de la batalla {Id}.");

    private void EnsureIsTurnOf(int playerId)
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
    }

    private void EnsureSkillCanBeCast(int playerId, int skillId, IEnumerable<int> mandatorySkillIds)
    {
        if (turns.Any(turn => turn.Player.Id == playerId && turn.Skill.Id == skillId))
        {
            throw new SkillAlreadyUsedInBattleException($"El jugador {playerId} ya lanzó la skill {skillId} en esta batalla.");
        }

        var ownTurns = turns.Where(turn => turn.Player.Id == playerId).ToList();
        var pendingMandatorySkillIds = mandatorySkillIds.Except(ownTurns.Select(turn => turn.Skill.Id)).ToList();
        if (pendingMandatorySkillIds.Count >= TurnsPerPlayer - ownTurns.Count && !pendingMandatorySkillIds.Contains(skillId))
        {
            throw new MandatorySkillRequiredException(
                $"Al jugador {playerId} le quedan tantas obligatorias pendientes como turnos: debe lanzar una de las skills {string.Join(", ", pendingMandatorySkillIds)}.");
        }
    }
}