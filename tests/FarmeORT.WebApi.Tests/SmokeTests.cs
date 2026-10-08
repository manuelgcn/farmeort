using FarmeORT.WebApi.Controllers;

using Microsoft.AspNetCore.Mvc;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class SmokeTests
{
    [TestMethod]
    public void HealthControllerReturnsOk()
    {
        var controller = new HealthController();

        var result = controller.Get();

        Assert.IsInstanceOfType<OkObjectResult>(result);
    }
}