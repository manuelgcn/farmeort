using FarmeORT.Models;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Filters;

public static class InvalidSessionResponse
{
    public static ObjectResult Create() => new(
        new ErrorResponse(StatusCodes.Status401Unauthorized, "Unauthorized", "La sesión es inválida.", []))
    {
        StatusCode = StatusCodes.Status401Unauthorized,
    };
}