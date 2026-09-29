using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Sessions;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Controllers;

[ApiController]
[Route("api/v1/sessions")]
public sealed class SessionsController(ISessionService sessions) : ControllerBase
{
    [HttpPost]
    [AllowAnonymous]
    public IActionResult Login(LoginRequest request) =>
        Ok(new SessionResponse(sessions.Login(request.Email, request.Password).Token));

    [HttpDelete]
    [AuthenticationFilter]
    public IActionResult Logout()
    {
        sessions.Logout(Request.Headers.Authorization.ToString());
        return NoContent();
    }
}
