using FarmeORT.Domain;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class AuthorizationFilterAttribute : TypeFilterAttribute
{
    public AuthorizationFilterAttribute(params Role[] allowedRoles) : base(typeof(AuthorizationFilter))
    {
        Arguments = [allowedRoles];
        Order = -1;
    }

    public AuthorizationFilterAttribute(Role requiredRole) : base(typeof(AuthorizationFilter))
    {
        Arguments = [requiredRole];
        Order = -1;
    }
}
