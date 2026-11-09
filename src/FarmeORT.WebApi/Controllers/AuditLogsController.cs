using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.AuditLogs;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Controllers;

[ApiController]
[Route("api/v1/audit-logs")]
[AuthenticationFilter]
[AuthorizationFilter(Role.Administrator)]
public sealed class AuditLogsController(IAuditLogService auditLogs, TimeProvider clock) : ControllerBase
{
    [HttpGet]
    public IActionResult Get([FromQuery] AuditLogQuery query)
    {
        var logs = auditLogs.Find(query.ParseEntityName(), query.RequireEntityId(), query.ParseFrom(), query.ParseTo());
        var zone = clock.LocalTimeZone;
        return Ok(logs.Select(log => AuditLogResponse.FromEntity(log, zone)));
    }
}