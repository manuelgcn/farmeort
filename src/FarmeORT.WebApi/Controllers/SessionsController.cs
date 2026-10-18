using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Sessions;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Controllers;

[ApiController]
[Route("api/v1/sessions")]
public sealed class SessionsController(ISessionService sessions) : ControllerBase
{
    [HttpPost]
    public IActionResult Login(LoginRequest request) =>
        Ok(SessionResponse.FromEntity(sessions.Login(request.Email, request.Password)));

    [HttpDelete]
    [AuthenticationFilter]
    public IActionResult Logout()
    {
        sessions.Logout(Request.Headers.Authorization.ToString());
        return NoContent();
    }
}