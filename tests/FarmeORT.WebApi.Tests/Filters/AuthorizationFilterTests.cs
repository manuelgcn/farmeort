using FarmeORT.Domain;
using FarmeORT.Models;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace FarmeORT.WebApi.Tests.Filters;

[TestClass]
public sealed class AuthorizationFilterTests
{
    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    public void IncorrectRole_Returns403ErrorResponse(Role role)
    {
        var context = CreateContext(role);

        new AuthorizationFilter(Role.Administrator).OnAuthorization(context);

        AssertError(context, 403, "Forbidden", "No tiene permisos para realizar esta acción.");
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Administrator)]
    public void MatchingRole_UsesStoredUserAndContinuesWithoutToken(Role role)
    {
        var context = CreateContext(role);
        var user = context.HttpContext.Items[AuthenticatedUserContext.UserKey];

        new AuthorizationFilter(role).OnAuthorization(context);

        Assert.IsNull(context.Result);
        Assert.AreSame(user, context.HttpContext.Items[AuthenticatedUserContext.UserKey]);
    }

    [TestMethod]
    public void MissingAuthenticatedUser_FailsClosedWith401()
    {
        var context = new AuthorizationFilterContext(
            new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor()), []);

        new AuthorizationFilter(Role.Administrator).OnAuthorization(context);

        AssertError(context, 401, "Unauthorized", "La sesión es inválida.");
    }

    [TestMethod]
    public void Attribute_PassesRequiredRoleToFilter()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var attribute = new AuthorizationFilterAttribute(Role.Organizer);
        var filter = (IAuthorizationFilter)attribute.CreateInstance(provider);
        var context = CreateContext(Role.Organizer);

        filter.OnAuthorization(context);

        Assert.IsNull(context.Result);
    }

    private static AuthorizationFilterContext CreateContext(Role role)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Items[AuthenticatedUserContext.UserKey] = new User("Juan", "Perez", "Juan@example.com",
            "Juan123", "ValidPassword#123", new DateTime(2000, 1, 1), role);
        return new AuthorizationFilterContext(new ActionContext(httpContext, new RouteData(), new ActionDescriptor()), []);
    }

    private static void AssertError(AuthorizationFilterContext context, int status, string code, string message)
    {
        Assert.IsInstanceOfType<ObjectResult>(context.Result);
        var result = (ObjectResult)context.Result;
        Assert.AreEqual(status, result.StatusCode);
        Assert.IsInstanceOfType<ErrorResponse>(result.Value);
        var error = (ErrorResponse)result.Value;
        Assert.AreEqual(status, error.Status);
        Assert.AreEqual(code, error.Error);
        Assert.AreEqual(message, error.Message);
        Assert.HasCount(0, error.Details);
    }
}
