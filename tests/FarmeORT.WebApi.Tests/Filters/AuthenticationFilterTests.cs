using FarmeORT.BusinessLogic;
using FarmeORT.DataAccess;
using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

using Moq;

namespace FarmeORT.WebApi.Tests.Filters;

[TestClass]
public sealed class AuthenticationFilterTests
{
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    public void MissingOrBlankHeader_Returns401(string? header)
    {
        var service = new Mock<ISessionService>(MockBehavior.Strict);
        var context = CreateContext(header);

        new AuthenticationFilter(service.Object).OnAuthorization(context);

        AssertUnauthorized(context);
        service.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void OptionalWithoutHeader_ContinuesAsAnonymous()
    {
        var service = new Mock<ISessionService>(MockBehavior.Strict);
        var context = CreateContext(null);

        new AuthenticationFilter(service.Object, optional: true).OnAuthorization(context);

        Assert.IsNull(context.Result);
        Assert.IsFalse(context.HttpContext.Items.ContainsKey(AuthenticatedUserContext.UserKey));
        service.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void OptionalWithInvalidToken_Returns401()
    {
        var service = new SessionService(new InMemoryUserRepository(), new InMemorySessionRepository(), new FarmeORT.BusinessLogic.IdentityPasswordHasher());
        var context = CreateContext("unknown");

        new AuthenticationFilter(service, optional: true).OnAuthorization(context);

        AssertUnauthorized(context);
    }

    [TestMethod]
    public void MultipleHeaderValues_WithoutMatchingSessionReturn401()
    {
        var sessions = new InMemorySessionRepository();
        sessions.Add(new Session("first", CreateUser()));
        sessions.Add(new Session("second", CreateUser()));
        var service = new SessionService(new InMemoryUserRepository(), sessions, new FarmeORT.BusinessLogic.IdentityPasswordHasher());
        var context = CreateContext(null);
        context.HttpContext.Request.Headers.Authorization = new[] { "first", "second" };

        new AuthenticationFilter(service).OnAuthorization(context);

        AssertUnauthorized(context);
    }

    [TestMethod]
    [DataRow("unknown")]
    [DataRow("Bearer raw-token")]
    [DataRow("bearer raw-token")]
    public void ValueWithoutMatchingSession_Returns401ErrorResponse(string header)
    {
        var sessions = new InMemorySessionRepository();
        sessions.Add(new Session("raw-token", CreateUser()));
        var service = new SessionService(new InMemoryUserRepository(), sessions, new FarmeORT.BusinessLogic.IdentityPasswordHasher());
        var context = CreateContext(header);

        new AuthenticationFilter(service).OnAuthorization(context);

        AssertUnauthorized(context);
    }

    [TestMethod]
    public void ValidRawToken_ContinuesAndStoresExactUser()
    {
        var user = CreateUser();
        var service = new Mock<ISessionService>(MockBehavior.Strict);
        service.Setup(s => s.GetUserByToken("raw-token")).Returns(user);
        var context = CreateContext("raw-token");

        new AuthenticationFilter(service.Object).OnAuthorization(context);

        Assert.IsNull(context.Result);
        Assert.AreSame(user, context.HttpContext.Items[AuthenticatedUserContext.UserKey]);
        service.Verify(s => s.GetUserByToken("raw-token"), Times.Once);
        service.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void RemovedToken_Returns401()
    {
        var sessions = new InMemorySessionRepository();
        var session = new Session("removed", CreateUser());
        sessions.Add(session);
        var service = new SessionService(new InMemoryUserRepository(), sessions, new FarmeORT.BusinessLogic.IdentityPasswordHasher());
        service.Logout(session.Token);
        var context = CreateContext(session.Token);

        new AuthenticationFilter(service).OnAuthorization(context);

        AssertUnauthorized(context);
    }

    [TestMethod]
    public void Attribute_ResolvesFilterAndRunsBeforeRoleAuthorization()
    {
        var authentication = new AuthenticationFilterAttribute();
        var authorization = new AuthorizationFilterAttribute(Role.Administrator);
        var services = new ServiceCollection();
        services.AddSingleton(Mock.Of<ISessionService>());
        using var provider = services.BuildServiceProvider();

        Assert.IsInstanceOfType<AuthenticationFilter>(authentication.CreateInstance(provider));
        Assert.IsLessThan(authorization.Order, authentication.Order);
    }

    [TestMethod]
    public void OptionalAttribute_ResolvesFilterThatLetsAnonymousThrough()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Mock.Of<ISessionService>());
        using var provider = services.BuildServiceProvider();
        var context = CreateContext(null);

        var filter = (AuthenticationFilter)new AuthenticationFilterAttribute(optional: true).CreateInstance(provider);
        filter.OnAuthorization(context);

        Assert.IsNull(context.Result);
    }

    private static AuthorizationFilterContext CreateContext(string? header)
    {
        var httpContext = new DefaultHttpContext();
        if (header is not null)
        {
            httpContext.Request.Headers.Authorization = header;
        }

        return new AuthorizationFilterContext(new ActionContext(httpContext, new RouteData(), new ActionDescriptor()), []);
    }

    private static void AssertUnauthorized(AuthorizationFilterContext context)
    {
        Assert.IsInstanceOfType<ObjectResult>(context.Result);
        var result = (ObjectResult)context.Result;
        Assert.AreEqual(StatusCodes.Status401Unauthorized, result.StatusCode);
        Assert.IsInstanceOfType<ErrorResponse>(result.Value);
        var error = (ErrorResponse)result.Value;
        Assert.AreEqual(401, error.Status);
        Assert.AreEqual("Unauthorized", error.Error);
        Assert.AreEqual("La sesión es inválida.", error.Message);
        Assert.HasCount(0, error.Details);
        Assert.IsFalse(context.HttpContext.Items.ContainsKey(AuthenticatedUserContext.UserKey));
    }

    private static User CreateUser() => new("Juan", "Perez", "Juan@example.com", "Juan123",
        "ValidPassword#123", new DateTime(2000, 1, 1), Role.Player);
}