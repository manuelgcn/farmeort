using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.SkillImporters;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Controllers;

[ApiController]
[Route("api/v1/skill-importers")]
[AuthenticationFilter]
[AuthorizationFilter(Role.Administrator)]
public sealed class SkillImportersController(ISkillImportService importService) : ControllerBase
{
    private User CurrentUser => (User)HttpContext.Items[AuthenticatedUserContext.UserKey]!;

    [HttpGet]
    public IActionResult GetAll() => Ok(importService.GetImporters().Select(SkillImporterResponse.FromImporter));

    [HttpPost("{name}/imports")]
    public IActionResult Import(string name, SkillImportRequest request) =>
        Ok(SkillImportResponse.FromResult(importService.Import(name, request.ToArguments(), CurrentUser)));
}
