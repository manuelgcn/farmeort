using FarmeORT.Exceptions;
using FarmeORT.Models;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace FarmeORT.WebApi.Filters;

public sealed class ExceptionFilter(ILogger<ExceptionFilter> logger) : IExceptionFilter
{
    private const string GenericServerErrorMessage = "Ocurrió un error inesperado.";

    public void OnException(ExceptionContext context)
    {
        var statusCode = context.Exception switch
        {
            ValidationException => StatusCodes.Status400BadRequest,
            UnauthorizedException => StatusCodes.Status401Unauthorized,
            ForbiddenException => StatusCodes.Status403Forbidden,
            NotFoundException => StatusCodes.Status404NotFound,
            BusinessRuleException => StatusCodes.Status409Conflict,
            DbUpdateConcurrencyException => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError,
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(context.Exception, "Excepción no controlada.");
        }

        var errorResponse = context.Exception switch
        {
            DbUpdateConcurrencyException => new ErrorResponse(statusCode, "ConcurrencyConflict",
                "Los datos cambiaron mientras se procesaba la solicitud. Recargue los datos y vuelva a intentarlo.", []),
            _ when statusCode == StatusCodes.Status500InternalServerError =>
                new ErrorResponse(statusCode, "InternalServerError", GenericServerErrorMessage, []),
            _ => new ErrorResponse(statusCode, ErrorCodeFor(context.Exception), context.Exception.Message, []),
        };

        context.Result = new ObjectResult(errorResponse) { StatusCode = statusCode };
        context.ExceptionHandled = true;
    }

    private static string ErrorCodeFor(Exception exception)
    {
        const string exceptionSuffix = "Exception";

        var typeName = exception.GetType().Name;

        return typeName.EndsWith(exceptionSuffix, StringComparison.Ordinal)
            ? typeName[..^exceptionSuffix.Length]
            : typeName;
    }
}
