using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Skills;
using FarmeORT.Models.Tournaments;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Controllers;

[ApiController]
[Route("api/v1/tournaments")]
public sealed class TournamentsController(ITournamentService tournamentService) : ControllerBase
{
    [HttpPost]
    [AuthenticationFilter]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult Create(TournamentRequest request)
    {
        var createdTournament = tournamentService.Create(request.ToEntity());

        return CreatedAtAction(
            nameof(GetById),
            new { id = createdTournament.Id },
            TournamentResponse.FromEntity(createdTournament));
    }

    [HttpPut("{id:int}")]
    [AuthenticationFilter]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult Update(int id, TournamentRequest request) =>
        Ok(TournamentResponse.FromEntity(tournamentService.Update(id, request.ToEntity())));

    [HttpPatch("{id:int}")]
    [AuthenticationFilter]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult SetStatus(int id, SetTournamentStatusRequest request) =>
        Ok(TournamentResponse.FromEntity(tournamentService.SetStatus(id, request.ToStatus())));

    [HttpGet]
    [AuthenticationFilter(optional: true)]
    public IActionResult GetAll(
        [FromQuery] TournamentStatus? status,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] string? name,
        [FromQuery] int? mandatorySkillId)
    {
        var tournaments = tournamentService.GetAll(new TournamentFilter(status, from, to, name, mandatorySkillId), Viewer);

        return Ok(tournaments.Select(TournamentSummaryResponse.FromEntity));
    }

    // Solo Administrador hasta 1.3 (OD2-25), que abre la consulta y oculta los Cancelados a los anónimos.
    [HttpGet("{id:int}")]
    [AuthenticationFilter]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult GetById(int id) => Ok(TournamentResponse.FromEntity(tournamentService.GetById(id)));

    [HttpPut("{id:int}/mandatory-skills")]
    [AuthenticationFilter]
    [AuthorizationFilter(Role.Organizer)]
    public IActionResult SetMandatorySkills(int id, SetMandatorySkillsRequest request) =>
        Ok(tournamentService.SetMandatorySkills(id, request.ToSkillIds(), CurrentUser).Select(SkillResponse.FromEntity));

    // Pública como el catálogo de skills: el detalle de torneo (1.3) es anónimo y ya las expone.
    [HttpGet("{id:int}/mandatory-skills")]
    public IActionResult GetMandatorySkills(int id) =>
        Ok(tournamentService.GetMandatorySkills(id).Select(SkillResponse.FromEntity));

    private User CurrentUser => (User)HttpContext.Items[AuthenticatedUserContext.UserKey]!;

    // null para el anónimo en los GET con autenticación opcional.
    private User? Viewer => HttpContext.Items[AuthenticatedUserContext.UserKey] as User;
}