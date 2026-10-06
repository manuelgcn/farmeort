using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

// La batalla no conoce su torneo ni su ronda: el servicio los agrega al recorrer el agregado Tournament.
public sealed record BattleDetail(int TournamentId, int Round, Battle Battle);
