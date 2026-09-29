using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FarmeORT.WebApi.Filters;

public sealed class AuthenticationFilter(ISessionService sessions) : IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var values = context.HttpContext.Request.Headers.Authorization;
        var token = values.ToString();
        if (values.Count != 1 || string.IsNullOrWhiteSpace(token) || token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            context.Result = Unauthorized();
            return;
        }

        try
        {
            context.HttpContext.Items[AuthenticatedUserContext.UserKey] = sessions.GetUserByToken(token);
        }
        catch (UnauthorizedException)
        {
            context.Result = Unauthorized();
        }
    }

    private static ObjectResult Unauthorized() => new(
        new ErrorResponse(StatusCodes.Status401Unauthorized, "Unauthorized", "La sesión es inválida.", []))
    {
        StatusCode = StatusCodes.Status401Unauthorized,
    };
}
