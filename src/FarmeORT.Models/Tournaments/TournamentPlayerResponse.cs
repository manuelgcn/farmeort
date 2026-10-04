using FarmeORT.Domain;

namespace FarmeORT.Models.Tournaments;

public sealed record TournamentPlayerResponse(int Id, string Nickname, int Elo, RegistrationStatus Status)
{
    public static TournamentPlayerResponse FromEntity(Registration registration) => new(
        registration.Player.Id,
        registration.Player.Nickname,
        registration.Player.Elo,
        registration.Status);
}
