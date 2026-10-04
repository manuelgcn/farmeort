using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public sealed record TournamentFilter(
    TournamentStatus? Status = null,
    DateOnly? From = null,
    DateOnly? To = null,
    string? Name = null,
    int? MandatorySkillId = null);
