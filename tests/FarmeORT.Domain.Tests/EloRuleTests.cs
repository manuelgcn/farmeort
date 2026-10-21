using FarmeORT.Exceptions;

namespace FarmeORT.Domain.Tests;

[TestClass]
public sealed class EloRuleTests
{
    [TestMethod]
    public void NameShorterThanThreeCharsThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new EloRule { Name = "K3" });
    }
}
