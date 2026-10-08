using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public sealed record RegistrationFilter(int? TournamentId = null, RegistrationStatus? Status = null, DateOnly? From = null, DateOnly? To = null);