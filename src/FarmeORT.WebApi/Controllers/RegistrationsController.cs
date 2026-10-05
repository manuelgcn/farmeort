using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Registrations;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Controllers;

[ApiController]
[Route("api/v1/tournaments/{tournamentId:int}/registrations")]
[AuthenticationFilter]
[AuthorizationFilter(Role.Player)]
public sealed class RegistrationsController(IRegistrationService registrations) : ControllerBase
{
    [HttpPost]
    public IActionResult Register(int tournamentId) =>
        StatusCode(
            StatusCodes.Status201Created,
            RegistrationResponse.FromEntity(registrations.Register(tournamentId, CurrentPlayer)));

    [HttpPatch("{registrationId:int}")]
    public IActionResult SetStatus(int tournamentId, int registrationId, SetRegistrationStatusRequest request) =>
        Ok(RegistrationResponse.FromEntity(
            registrations.SetStatus(tournamentId, registrationId, request.ToStatus(), CurrentPlayer)));

    private User CurrentPlayer => (User)HttpContext.Items[AuthenticatedUserContext.UserKey]!;
}
