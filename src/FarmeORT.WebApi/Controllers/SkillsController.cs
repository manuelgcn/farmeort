using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Skills;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Controllers;

[ApiController]
[Route("api/v1/skills")]
public sealed class SkillsController(ISkillService skillService) : ControllerBase
{
    [HttpGet("{id:int}")]
    public IActionResult GetById(int id) => Ok(SkillResponse.FromEntity(skillService.GetById(id)));
}