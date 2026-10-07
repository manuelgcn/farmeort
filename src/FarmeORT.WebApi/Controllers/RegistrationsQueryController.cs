using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Registrations;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Controllers;

[ApiController]
[Route("api/v1/registrations")]
[AuthenticationFilter]
[AuthorizationFilter(Role.Player, Role.Organizer, Role.Administrator)]
public sealed class RegistrationsQueryController(IRegistrationService registrations) : ControllerBase
{
    // no-store: la respuesta depende de quién pregunta (cada rol ve un alcance distinto).
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult GetAll(
        [FromQuery] int? tournamentId,
        [FromQuery] RegistrationStatus? status,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to)
    {
        var entries = registrations.GetAll(new RegistrationFilter(tournamentId, status, from, to), CurrentUser);

        return Ok(entries.Select(RegistrationQueryResponse.FromEntity));
    }

    private User CurrentUser => (User)HttpContext.Items[AuthenticatedUserContext.UserKey]!;
}