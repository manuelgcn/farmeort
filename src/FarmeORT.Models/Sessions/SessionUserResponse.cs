using FarmeORT.Domain;

namespace FarmeORT.Models.Sessions;

public sealed record SessionUserResponse(int Id, string Nickname, Role Role);
