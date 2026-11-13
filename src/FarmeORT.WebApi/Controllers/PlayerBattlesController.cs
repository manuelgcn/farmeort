using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Battles;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Controllers;

[ApiController]
[Route("api/v1/players/me/battles")]
[AuthenticationFilter]
[AuthorizationFilter(Role.Player)]
public sealed class PlayerBattlesController(IBattleService battles) : ControllerBase
{
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Get()
    {
        new PlayerTurnBattlesQuery(Request.Query["myTurn"].ToArray(), Request.Query.ContainsKey("playerId")).Validate();
        return Ok(battles.GetMyTurnBattles(CurrentPlayer.Id).Select(PlayerTurnBattleResponse.FromEntity));
    }

    private User CurrentPlayer => (User)HttpContext.Items[AuthenticatedUserContext.UserKey]!;
}
