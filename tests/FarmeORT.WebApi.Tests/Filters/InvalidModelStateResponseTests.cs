using FarmeORT.Models;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Routing;

namespace FarmeORT.WebApi.Tests.Filters;

[TestClass]
public sealed class InvalidModelStateResponseTests
{
    [TestMethod]
    public void InvalidModelStateMapsTo400ValidationWithDetails()
    {
        var actionContext = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());
        actionContext.ModelState.AddModelError("$.difficulty", "The JSON value could not be converted.");

        var result = InvalidModelStateResponse.Create(actionContext);

        Assert.IsInstanceOfType<BadRequestObjectResult>(result);
        var errorResponse = (ErrorResponse)((BadRequestObjectResult)result).Value!;
        Assert.AreEqual(StatusCodes.Status400BadRequest, errorResponse.Status);
        Assert.AreEqual("Validation", errorResponse.Error);
        CollectionAssert.AreEqual(
            new[] { "$.difficulty: The JSON value could not be converted." },
            errorResponse.Details.ToList());
    }
}