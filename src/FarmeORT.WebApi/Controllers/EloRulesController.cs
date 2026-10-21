using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.EloRules;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Controllers;

// Las lecturas también son del Administrador: es quien asigna la regla al dar de alta un torneo.
[ApiController]
[Route("api/v1/elo-rules")]
[AuthenticationFilter]
[AuthorizationFilter(Role.Administrator)]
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
