using FarmeORT.Domain;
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
    public IActionResult Create(SkillRequest request)
    {
        var createdSkill = skillService.Create(request.ToEntity());

        return CreatedAtAction(nameof(GetById), new { id = createdSkill.Id }, SkillResponse.FromEntity(createdSkill));
    }

    // TODO auth: rol Administrador (OD2-18)
    [HttpPut("{id:int}")]
    public IActionResult Update(int id, SkillRequest request) =>
        Ok(SkillResponse.FromEntity(skillService.Update(id, request.ToEntity())));

    // TODO auth: rol Administrador (OD2-18)
    [HttpPatch("{id:int}")]
    public IActionResult SetActive(int id, SetSkillActiveRequest request) =>
        Ok(SkillResponse.FromEntity(skillService.SetActive(id, request.ToIsActive())));

    [HttpGet]
    public IActionResult GetAll(
        [FromQuery] bool? active,
        [FromQuery] SkillCategory? category,
        [FromQuery] int? difficulty,
        [FromQuery] string? name)
    {
        var skills = skillService.GetAll(new SkillFilter(active, category, difficulty, name));

        return Ok(skills.Select(SkillResponse.FromEntity));
    }

    [HttpGet("{id:int}")]
    public IActionResult GetById(int id) => Ok(SkillResponse.FromEntity(skillService.GetById(id)));
}