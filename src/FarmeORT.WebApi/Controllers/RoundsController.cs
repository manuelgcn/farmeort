using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Rounds;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Controllers;

[ApiController]
[Route("api/v1/tournaments/{id:int}/rounds")]
public sealed class RoundsController(IRoundService rounds, ITournamentService tournaments) : ControllerBase
{
    [HttpPost]
    [AuthenticationFilter]
    [AuthorizationFilter(Role.Organizer)]
    public IActionResult Generate(int id) =>
        StatusCode(StatusCodes.Status201Created, RoundResponse.FromEntity(rounds.Generate(id, CurrentUser.Id)));

    [HttpGet]
    [AuthenticationFilter(optional: true)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult GetAll(int id) =>
        Ok(tournaments.GetDetail(id, Viewer).Tournament.GetRounds().Select(RoundResponse.FromEntity).ToList());

    private User CurrentUser => (User)HttpContext.Items[AuthenticatedUserContext.UserKey]!;

    private User? Viewer => HttpContext.Items[AuthenticatedUserContext.UserKey] as User;
}
