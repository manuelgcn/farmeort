using FarmeORT.Domain;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Controllers;

[ApiController]
[Route("api/v1/audit-logs")]
[AuthenticationFilter]
[AuthorizationFilter(Role.Administrator)]
public sealed class AuditLogsController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok();
}