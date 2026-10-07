using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Users;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Controllers;

[ApiController]
[Route("api/v1/users")]
[AuthenticationFilter]
[AuthorizationFilter(Role.Administrator)]
public sealed class UsersController(IUserService userService) : ControllerBase
{
    [HttpPost]
    public IActionResult Create(CreateUserRequest request)
    {
        var user = userService.Create(request.ToCreation());
        return CreatedAtAction(nameof(GetById), new { id = user.Id }, UserResponse.FromEntity(user));
    }

    [HttpGet]
    public IActionResult GetAll([FromQuery] string? name, [FromQuery] string? lastName, [FromQuery] string? nickname) =>
        Ok(userService.GetAll(new UserFilter(name, lastName, nickname)).Select(UserResponse.FromEntity));

    [HttpGet("{id:int}")]
    public IActionResult GetById(int id) => Ok(UserResponse.FromEntity(userService.GetById(id)));

    [HttpPut("{id:int}")]
    public IActionResult Update(int id, UpdateUserRequest request)
    {
        var currentAdmin = (User)HttpContext.Items[AuthenticatedUserContext.UserKey]!;
        return Ok(UserResponse.FromEntity(userService.Update(currentAdmin, id, request.ToUpdate())));
    }

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        var currentAdmin = (User)HttpContext.Items[AuthenticatedUserContext.UserKey]!;
        userService.Delete(currentAdmin, id);
        return NoContent();
    }
}