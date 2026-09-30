using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;

using Microsoft.AspNetCore.Mvc.Filters;

namespace FarmeORT.WebApi.Filters;

public sealed class AuthenticationFilter(ISessionService sessions) : IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var token = context.HttpContext.Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(token))
        {
            context.Result = InvalidSessionResponse.Create();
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