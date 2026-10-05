using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;

using Microsoft.AspNetCore.Mvc.Filters;

namespace FarmeORT.WebApi.Filters;

// Con optional, un request sin token sigue como anónimo; un token inválido igual da 401.
public sealed class AuthenticationFilter(ISessionService sessions, bool optional = false) : IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var token = context.HttpContext.Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(token))
        {
            if (!optional)
            {
                context.Result = InvalidSessionResponse.Create();
            }

            return;
        }

        try
        {
            context.HttpContext.Items[AuthenticatedUserContext.UserKey] = sessions.GetUserByToken(token);
        }
        catch (UnauthorizedException)
        {
            context.Result = InvalidSessionResponse.Create();
        }
    }
}