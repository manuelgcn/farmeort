using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Ranking;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Controllers;

[ApiController]
[Route("api/v1/ranking")]
public sealed class RankingController(IRankingService rankingService) : ControllerBase
{
    [HttpGet]
    public IActionResult GetRanking([FromQuery] int top = 10, [FromQuery] int? tournamentId = null) =>
        Ok(rankingService.GetRanking(top, tournamentId).Select(RankingResponse.FromEntity));
}
