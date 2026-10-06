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
            TurnResponse.FromEntity(battles.CastSkill(id, CurrentUser.Id, request.SkillId!.Value)));

    private User CurrentUser => (User)HttpContext.Items[AuthenticatedUserContext.UserKey]!;
}
