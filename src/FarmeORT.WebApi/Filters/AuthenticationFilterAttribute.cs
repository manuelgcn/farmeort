using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class AuthenticationFilterAttribute : TypeFilterAttribute
{
    public AuthenticationFilterAttribute(bool optional = false) : base(typeof(AuthenticationFilter))
    {
        Arguments = [optional];
        Order = -2;
    }
}