using FarmeORT.IBusinessLogic;
using FarmeORT.Models;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Controllers;

[ApiController]
[Route("api/v1/players")]
public sealed class PlayersController : ControllerBase
{
    private readonly IUserService _userService;

    public PlayersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpPost]
    [AllowAnonymous]
    public IActionResult Register(RegisterPlayerRequest request) =>
        StatusCode(StatusCodes.Status201Created, PlayerResponse.FromEntity(_userService.Register(request.ToCreation())));
}