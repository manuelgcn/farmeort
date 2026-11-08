using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Skills;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Controllers;

[ApiController]
[Route("api/v1/skills")]
public sealed class SkillsController(ISkillService skillService) : ControllerBase
{
    private User CurrentUser => (User)HttpContext.Items[AuthenticatedUserContext.UserKey]!;
    [HttpPost]
    [AuthenticationFilter]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult Create(SkillRequest request)
    {
        var createdSkill = skillService.Create(request.ToCreation(), CurrentUser, importerName: null);

        return CreatedAtAction(nameof(GetById), new { id = createdSkill.Id }, SkillResponse.FromEntity(createdSkill));
    }

    [HttpPut("{id:int}")]
    [AuthenticationFilter]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult Update(int id, SkillRequest request) =>
        Ok(SkillResponse.FromEntity(skillService.Update(id, request.ToEntity(), CurrentUser)));

    [HttpPatch("{id:int}")]
    [AuthenticationFilter]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult SetActive(int id, SetSkillActiveRequest request) =>
        Ok(SkillResponse.FromEntity(skillService.SetActive(id, request.ToIsActive(), CurrentUser)));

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

    private User CurrentUser => (User)HttpContext.Items[AuthenticatedUserContext.UserKey]!;
}
