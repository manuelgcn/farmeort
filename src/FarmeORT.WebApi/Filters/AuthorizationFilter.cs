using FarmeORT.Domain;
using FarmeORT.Models;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FarmeORT.WebApi.Filters;

public sealed class AuthorizationFilter(Role requiredRole) : IAuthorizationFilter
{
    private readonly Role[] allowedRoles = [requiredRole];

    public AuthorizationFilter(Role[] allowedRoles) : this(default(Role))
    {
        this.allowedRoles = allowedRoles;
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (context.HttpContext.Items[AuthenticatedUserContext.UserKey] is not User user)
        {
            context.Result = InvalidSessionResponse.Create();
            return;
        }

        if (!allowedRoles.Contains(user.Role))
        {
            context.Result = new ObjectResult(
                new ErrorResponse(StatusCodes.Status403Forbidden, "Forbidden", "No tiene permisos para realizar esta acción.", []))
            {
                StatusCode = StatusCodes.Status403Forbidden,
            };
        }
    }
}
