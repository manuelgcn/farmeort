using FarmeORT.IBusinessLogic;
using FarmeORT.Models.EloRules;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Controllers;

[ApiController]
[Route("api/v1/elo-rules")]
public sealed class EloRulesController(IEloRuleService eloRuleService) : ControllerBase
{
    [HttpPost]
    public IActionResult Create(EloRuleRequest request)
    {
        var createdRule = eloRuleService.Create(request.ToEntity());

        return CreatedAtAction(nameof(GetById), new { id = createdRule.Id }, EloRuleResponse.FromEntity(createdRule));
    }

    [HttpPut("{id:int}")]
    public IActionResult Update(int id, EloRuleRequest request) =>
        Ok(EloRuleResponse.FromEntity(eloRuleService.Update(id, request.ToEntity())));

    [HttpGet]
    public IActionResult GetAll() => Ok(eloRuleService.GetAll().Select(EloRuleResponse.FromEntity));

    [HttpGet("{id:int}")]
    public IActionResult GetById(int id) => Ok(EloRuleResponse.FromEntity(eloRuleService.GetById(id)));
}
