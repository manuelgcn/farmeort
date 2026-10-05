using FarmeORT.Exceptions;

namespace FarmeORT.Domain;

public sealed class Battle
{
    public int Id { get; set; }
    public BattleStatus Status { get; private set; } = BattleStatus.Pending;
    public IReadOnlyList<BattleParticipant> Participants { get; }
    public BattleParticipant CurrentParticipant { get; private set; }
    public string? VerdictComment { get; private set; }
    public DateTime? FinishedAt { get; private set; }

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
}
