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
        var createdTournament = tournamentService.Create(request.ToEntity(), CurrentUser);

        return CreatedAtAction(
            nameof(GetById),
            new { id = createdTournament.Id },
            TournamentResponse.FromEntity(createdTournament));
    }

    [HttpPut("{id:int}")]
    [AuthenticationFilter]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult Update(int id, TournamentRequest request) =>
        Ok(TournamentResponse.FromEntity(tournamentService.Update(id, request.ToEntity(), CurrentUser)));

    [HttpPatch("{id:int}")]
    [AuthenticationFilter]
    [AuthorizationFilter(Role.Administrator, Role.Organizer)]
    public IActionResult SetStatus(int id, SetTournamentStatusRequest request) =>
        Ok(TournamentResponse.FromEntity(tournamentService.SetStatus(id, request.ToStatus(), CurrentUser, request.Reason)));

    // no-store: la respuesta depende de quién pregunta (el anónimo no ve Cancelados) y cambia con cada batalla.
    [HttpGet]
    [AuthenticationFilter(optional: true)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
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

    [HttpGet("{id:int}")]
    [AuthenticationFilter(optional: true)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult GetById(int id) => Ok(TournamentDetailResponse.FromEntity(tournamentService.GetDetail(id, Viewer)));

    [HttpPut("{id:int}/mandatory-skills")]
    [AuthenticationFilter]
    [AuthorizationFilter(Role.Organizer)]
    public IActionResult SetMandatorySkills(int id, SetMandatorySkillsRequest request) =>
        Ok(tournamentService.SetMandatorySkills(id, request.ToSkillIds(), CurrentUser).Select(SkillResponse.FromEntity));

    // Comparte la visibilidad del detalle: el anónimo no ve torneos Cancelados.
    [HttpGet("{id:int}/mandatory-skills")]
    [AuthenticationFilter(optional: true)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult GetMandatorySkills(int id) =>
        Ok(tournamentService.GetDetail(id, Viewer).MandatorySkills.Select(SkillResponse.FromEntity));

    private User CurrentUser => (User)HttpContext.Items[AuthenticatedUserContext.UserKey]!;

    // null para el anónimo en los GET con autenticación opcional.
    private User? Viewer => HttpContext.Items[AuthenticatedUserContext.UserKey] as User;
}