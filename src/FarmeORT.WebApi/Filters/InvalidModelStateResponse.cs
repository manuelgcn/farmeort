using FarmeORT.Models;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Filters;

public static class InvalidModelStateResponse
{
    private const string InvalidRequestMessage = "La solicitud tiene campos con un tipo o formato inválido.";

    public static IActionResult Create(ActionContext context)
    {
        var details = context.ModelState
            .SelectMany(entry => entry.Value!.Errors.Select(error => $"{entry.Key}: {error.ErrorMessage}"))
            .ToList();

        return new BadRequestObjectResult(
            new ErrorResponse(StatusCodes.Status400BadRequest, "Validation", InvalidRequestMessage, details));
    }
}