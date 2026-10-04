using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public sealed record TournamentDetail(
    Tournament Tournament,
    User Organizer,
    IReadOnlyList<Skill> MandatorySkills,
    IReadOnlyList<Registration> Players);
