using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Battles;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Controllers;

[ApiController]
[Route("api/v1/battles")]
public sealed class BattlesController(IBattleService battles) : ControllerBase
{
    [HttpPost("{id:int}/turns")]
    [AuthenticationFilter]
    [AuthorizationFilter(Role.Player)]
    public IActionResult CastSkill(int id, CastSkillRequest request) =>
        StatusCode(StatusCodes.Status201Created,
            TurnResponse.FromEntity(battles.CastSkill(id, CurrentUser.Id, request.ToSkillId())));

    [HttpPost("{id:int}/verdict")]
    [AuthenticationFilter]
    [AuthorizationFilter(Role.Organizer)]
    public IActionResult Resolve(int id, ResolveBattleRequest request) =>
        Ok(VerdictResponse.FromEntity(battles.Resolve(id, CurrentUser.Id, request.ToWinnerId(), request.Comment)));

    // Cualquier rol autenticado; el alcance (propias, de sus torneos o todas) lo aplica el servicio.
    [HttpGet]
    [AuthenticationFilter]
    public IActionResult GetAll(
        [FromQuery] int? tournamentId,
        [FromQuery] BattleStatus? status,
        [FromQuery] int? round,
        [FromQuery] int? playerId) =>
        Ok(battles.GetAll(new BattleFilter(tournamentId, status, round, playerId), CurrentUser)
            .Select(BattleSummaryResponse.FromEntity));

    [HttpGet("{id:int}")]
    [AuthenticationFilter]
    public IActionResult GetById(int id) => Ok(BattleDetailResponse.FromEntity(battles.GetDetail(id, CurrentUser)));

    private User CurrentUser => (User)HttpContext.Items[AuthenticatedUserContext.UserKey]!;
}