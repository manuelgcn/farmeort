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

    [TestMethod]
    public void NameLongerThanThirtyCharsThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new EloRule { Name = new string('A', 31) });
    }

    [TestMethod]
    public void NullNameThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new EloRule { Name = null! });
    }

    [TestMethod]
    public void NameOfOnlySpacesThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new EloRule { Name = "      " });
    }

    [TestMethod]
    public void NameIsStoredWithoutSurroundingSpaces()
    {
        var rule = new EloRule { Name = "  Estándar  " };

        Assert.AreEqual("Estándar", rule.Name);
    }

    [TestMethod]
    public void NameOfThreeCharsIsAccepted()
    {
        var rule = new EloRule { Name = "K16" };

        Assert.AreEqual("K16", rule.Name);
    }

    [TestMethod]
    public void NameOfThirtyCharsIsAccepted()
    {
        var rule = new EloRule { Name = new string('A', 30) };

        Assert.AreEqual(new string('A', 30), rule.Name);
    }

    [TestMethod]
    public void NegativeKFactorThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new EloRule { KFactor = -1 });
    }

    [TestMethod]
    public void KFactorAboveSixtyFourThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new EloRule { KFactor = 65 });
    }

    [TestMethod]
    public void KFactorOfZeroIsAccepted()
    {
        var rule = new EloRule { KFactor = 0 };

        Assert.AreEqual(0, rule.KFactor);
    }

    [TestMethod]
    public void KFactorOfSixtyFourIsAccepted()
    {
        var rule = new EloRule { KFactor = 64 };

        Assert.AreEqual(64, rule.KFactor);
    }
}
