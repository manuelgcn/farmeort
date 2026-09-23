using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Skills;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Controllers;

[ApiController]
[Route("api/v1/skills")]
public sealed class SkillsController(ISkillService skillService) : ControllerBase
{
    // TODO auth: rol Administrador (OD2-18)
    [HttpPost]
    public IActionResult Create(CreateSkillRequest request)
    {
        var createdSkill = skillService.Create(request.ToEntity());

        return CreatedAtAction(nameof(GetById), new { id = createdSkill.Id }, SkillResponse.FromEntity(createdSkill));
    }

    [HttpGet("{id:int}")]
    public IActionResult GetById(int id) => Ok(SkillResponse.FromEntity(skillService.GetById(id)));
}