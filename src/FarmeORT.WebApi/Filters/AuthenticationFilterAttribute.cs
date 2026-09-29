using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class AuthenticationFilterAttribute : TypeFilterAttribute
{
    public AuthenticationFilterAttribute() : base(typeof(AuthenticationFilter))
    {
        Order = -2;
    }
}
