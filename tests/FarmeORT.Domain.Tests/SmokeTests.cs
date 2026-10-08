namespace FarmeORT.Domain.Tests;

[TestClass]
public sealed class SmokeTests
{
    [TestMethod]
    public void ProjectCompilesAndTestsRun()
    {
        Assert.IsNotNull(typeof(SmokeTests).Assembly);
    }
}