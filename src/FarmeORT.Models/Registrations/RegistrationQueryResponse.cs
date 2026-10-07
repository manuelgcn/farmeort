using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;

namespace FarmeORT.Models.Registrations;

public sealed record RegistrationQueryResponse(
    int Id,
    int TournamentId,
    string TournamentCode,
    int PlayerId,
    string Nickname,
    int Elo,
    RegistrationStatus Status,
    DateOnly RegisteredAt)
{
    public static RegistrationQueryResponse FromEntity(RegistrationEntry entry) => new(
        entry.Registration.Id,
        entry.Tournament.Id,
        entry.Tournament.Code,
        entry.Registration.Player.Id,
        entry.Registration.Player.Nickname,
        entry.Registration.Player.Elo,
        entry.Registration.Status,
        entry.Registration.RegisteredAt);
}