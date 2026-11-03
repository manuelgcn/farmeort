using FarmeORT.Exceptions;
using FarmeORT.Models;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using Moq;

namespace FarmeORT.WebApi.Tests.Filters;

[TestClass]
public sealed class ExceptionFilterTests
{
    private readonly Mock<ILogger<ExceptionFilter>> logger = new();

    [TestMethod]
    public void PersistenceConcurrencyConflictMapsTo409WithoutExposingInternalDetails()
    {
        var response = RunFilter(new DbUpdateConcurrencyException("UPDATE Users SET Elo; token secreto de base"));

        Assert.AreEqual(409, response.Status);
        Assert.AreEqual("ConcurrencyConflict", response.Error);
        Assert.AreEqual("Los datos cambiaron mientras se procesaba la solicitud. Recargue los datos y vuelva a intentarlo.", response.Message);
        Assert.IsEmpty(response.Details);
        logger.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void ValidationExceptionMapsTo400()
    {
        var errorResponse = RunFilter(new ValidationException("nickname demasiado corto"));

        Assert.AreEqual(StatusCodes.Status400BadRequest, errorResponse.Status);
        Assert.AreEqual("Validation", errorResponse.Error);
        Assert.AreEqual("nickname demasiado corto", errorResponse.Message);
    }

    [TestMethod]
    public void UnauthorizedExceptionMapsTo401()
    {
        var errorResponse = RunFilter(new UnauthorizedException("token inválido"));

        Assert.AreEqual(StatusCodes.Status401Unauthorized, errorResponse.Status);
        Assert.AreEqual("Unauthorized", errorResponse.Error);
        Assert.AreEqual("token inválido", errorResponse.Message);
    }

    [TestMethod]
    public void ForbiddenExceptionMapsTo403()
    {
        var errorResponse = RunFilter(new ForbiddenException("rol insuficiente"));

        Assert.AreEqual(StatusCodes.Status403Forbidden, errorResponse.Status);
        Assert.AreEqual("Forbidden", errorResponse.Error);
        Assert.AreEqual("rol insuficiente", errorResponse.Message);
    }

    [TestMethod]
    public void NotFoundExceptionMapsTo404()
    {
        var errorResponse = RunFilter(new NotFoundException("torneo inexistente"));

        Assert.AreEqual(StatusCodes.Status404NotFound, errorResponse.Status);
        Assert.AreEqual("NotFound", errorResponse.Error);
        Assert.AreEqual("torneo inexistente", errorResponse.Message);
    }

    [TestMethod]
    public void BusinessRuleExceptionMapsTo409()
    {
        var errorResponse = RunFilter(new BusinessRuleException("el torneo no está Abierto"));

        Assert.AreEqual(StatusCodes.Status409Conflict, errorResponse.Status);
        Assert.AreEqual("BusinessRule", errorResponse.Error);
        Assert.AreEqual("el torneo no está Abierto", errorResponse.Message);
    }

    [TestMethod]
    public void UnrelatedDatabaseFailureRemains500WithGenericMessage()
    {
        var response = RunFilter(new DbUpdateException("SQL interno", new InvalidOperationException("Conexión interrumpida")));
        Assert.AreEqual(500, response.Status);
        Assert.AreEqual("InternalServerError", response.Error);
        Assert.AreEqual("Ocurrió un error inesperado.", response.Message);
        Assert.IsEmpty(response.Details);
    }

    [TestMethod]
    public void UnknownExceptionMapsTo500WithGenericMessage()
    {
        var errorResponse = RunFilter(new InvalidOperationException("detalle interno sensible"));

        Assert.AreEqual(StatusCodes.Status500InternalServerError, errorResponse.Status);
        Assert.AreEqual("InternalServerError", errorResponse.Error);
        Assert.AreNotEqual("detalle interno sensible", errorResponse.Message);
    }

    // El 500 oculta el detalle al cliente: sin el log no queda rastro de qué falló.
    [TestMethod]
    public void UnknownExceptionIsLoggedAsError()
    {
        var exception = new InvalidOperationException("detalle interno sensible");

        RunFilter(exception);

        logger.Verify(l => l.Log(LogLevel.Error, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), exception,
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }

    // Un rechazo de negocio es una respuesta esperada, no un error del servidor.
    [TestMethod]
    public void DomainExceptionIsNotLogged()
    {
        RunFilter(new BusinessRuleException("el torneo no está Abierto"));

        logger.VerifyNoOtherCalls();
    }

    private ErrorResponse RunFilter(Exception exception)
    {
        var actionContext = new ActionContext(
            new DefaultHttpContext(),
            new RouteData(),
            new ActionDescriptor());

        var exceptionContext = new ExceptionContext(actionContext, [])
        {
            Exception = exception,
        };

        new ExceptionFilter(logger.Object).OnException(exceptionContext);

        Assert.IsInstanceOfType<ObjectResult>(exceptionContext.Result);
        var objectResult = (ObjectResult)exceptionContext.Result;

        Assert.AreEqual(objectResult.StatusCode, ((ErrorResponse)objectResult.Value!).Status);
        Assert.IsTrue(exceptionContext.ExceptionHandled);

        return (ErrorResponse)objectResult.Value!;
    }
}