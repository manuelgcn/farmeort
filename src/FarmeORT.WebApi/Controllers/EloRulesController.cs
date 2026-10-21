using FarmeORT.IBusinessLogic;
using FarmeORT.Models.EloRules;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Controllers;

[ApiController]
[Route("api/v1/elo-rules")]
public sealed class EloRulesController(IEloRuleService eloRuleService) : ControllerBase
{
    [HttpGet("{id:int}")]
    public IActionResult GetById(int id) => Ok(EloRuleResponse.FromEntity(eloRuleService.GetById(id)));
}
