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
    public IActionResult Register(RegisterPlayerRequest request)
    {
        var user = _userService.Register(
            request.Name,
            request.LastName,
            request.Email,
            request.Nickname,
            request.Password,
            request.BirthDate);

        var response = new PlayerResponse
        {
            Id = user.Id,
            Name = user.Name,
            LastName = user.LastName,
            Email = user.Email,
            Nickname = user.Nickname,
            BirthDate = user.BirthDate,
            Elo = user.Elo,
        };

        return StatusCode(StatusCodes.Status201Created, response);
    }
}