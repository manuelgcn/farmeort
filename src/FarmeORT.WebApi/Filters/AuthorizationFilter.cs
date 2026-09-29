using FarmeORT.Domain;
using FarmeORT.Models;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FarmeORT.WebApi.Filters;

public sealed class AuthorizationFilter(Role requiredRole) : IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (context.HttpContext.Items[AuthenticatedUserContext.UserKey] is not User user)
        {
            context.Result = new ObjectResult(
                new ErrorResponse(StatusCodes.Status401Unauthorized, "Unauthorized", "La sesión es inválida.", []))
            {
                StatusCode = StatusCodes.Status401Unauthorized,
            };
            return;
        }

        if (user.Role != requiredRole)
        {
            context.Result = new ObjectResult(
                new ErrorResponse(StatusCodes.Status403Forbidden, "Forbidden", "No tiene permisos para realizar esta acción.", []))
            {
                StatusCode = StatusCodes.Status403Forbidden,
            };
        }
    }
}
