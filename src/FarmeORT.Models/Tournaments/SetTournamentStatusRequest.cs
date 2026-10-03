using FarmeORT.Domain;

namespace FarmeORT.Models.Tournaments;

public sealed record SetTournamentStatusRequest(TournamentStatus? Status)
{
    public TournamentStatus ToStatus() => Status.GetValueOrDefault();
}