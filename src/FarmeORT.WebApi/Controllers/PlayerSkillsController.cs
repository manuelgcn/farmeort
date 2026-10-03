using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.PlayerSkills;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Controllers;

[ApiController]
[Route("api/v1/players/me/skills")]
[AuthenticationFilter]
[AuthorizationFilter(Role.Player)]
public sealed class PlayerSkillsController(IPlayerSkillService repertoire) : ControllerBase
{
    [HttpPost]
    public IActionResult Add(AddPlayerSkillRequest request)
    {
        var declaration = repertoire.Add(CurrentPlayer, request.ToSkillId(), request.ToLevel(), request.ToDeclarationDate());

        return StatusCode(StatusCodes.Status201Created, PlayerSkillResponse.FromEntity(declaration));
    }

    [HttpGet]
    public IActionResult GetAll() => Ok(repertoire.GetAll(CurrentPlayer).Select(PlayerSkillResponse.FromEntity));

    [HttpDelete("{skillId:int}")]
    public IActionResult Remove(int skillId)
    {
        repertoire.Remove(CurrentPlayer, skillId);
        return NoContent();
    }

    private User CurrentPlayer => (User)HttpContext.Items[AuthenticatedUserContext.UserKey]!;
}
