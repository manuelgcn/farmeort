using FarmeORT.Exceptions;

namespace FarmeORT.Domain.Tests;

[TestClass]
public sealed class SkillTests
{
    [TestMethod]
    public void CodeShorterThanFiveCharsThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Skill { Code = "SIXS" });
    }

    [TestMethod]
    public void CodeLongerThanTwentyCharsThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Skill { Code = new string('A', 21) });
    }

    [TestMethod]
    public void CodeWithNonAlphanumericCharsThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Skill { Code = "SIX-SEVEN" });
    }

    [TestMethod]
    public void NullCodeThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Skill { Code = null! });
    }

    [TestMethod]
    public void CodeIsStoredWithoutSurroundingSpaces()
    {
        var skill = new Skill { Code = "  SIXSEVEN  " };

        Assert.AreEqual("SIXSEVEN", skill.Code);
    }

    [TestMethod]
    public void CodeOfFiveCharsIsAccepted()
    {
        var skill = new Skill { Code = "SIX67" };

        Assert.AreEqual("SIX67", skill.Code);
    }

    [TestMethod]
    public void CodeOfTwentyCharsIsAccepted()
    {
        var skill = new Skill { Code = new string('A', 20) };

        Assert.AreEqual(new string('A', 20), skill.Code);
    }

    [TestMethod]
    public void NameShorterThanThreeCharsThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Skill { Name = "Si" });
    }

    [TestMethod]
    public void NameLongerThanFortyCharsThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Skill { Name = new string('A', 41) });
    }

    [TestMethod]
    public void NullNameThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Skill { Name = null! });
    }

    [TestMethod]
    public void WhitespaceOnlyNameThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Skill { Name = "   " });
    }

    [TestMethod]
    public void NameIsStoredWithoutSurroundingSpaces()
    {
        var skill = new Skill { Name = "  Aura  " };

        Assert.AreEqual("Aura", skill.Name);
    }

    [TestMethod]
    public void NameOfThreeCharsIsAccepted()
    {
        var skill = new Skill { Name = "Sis" };

        Assert.AreEqual("Sis", skill.Name);
    }

    [TestMethod]
    public void NameOfFortyCharsIsAccepted()
    {
        var skill = new Skill { Name = new string('A', 40) };

        Assert.AreEqual(new string('A', 40), skill.Name);
    }

    [TestMethod]
    public void DescriptionShorterThanTwentyCharsThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Skill { Description = new string('A', 19) });
    }

    [TestMethod]
    public void DescriptionLongerThanThreeHundredCharsThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Skill { Description = new string('A', 301) });
    }

    [TestMethod]
    public void NullDescriptionThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Skill { Description = null! });
    }

    [TestMethod]
    public void DescriptionIsStoredWithoutSurroundingSpaces()
    {
        var skill = new Skill { Description = "  Cruzar los brazos y mirar fijo  " };

        Assert.AreEqual("Cruzar los brazos y mirar fijo", skill.Description);
    }

    [TestMethod]
    public void DescriptionOfTwentyCharsIsAccepted()
    {
        var skill = new Skill { Description = new string('A', 20) };

        Assert.AreEqual(new string('A', 20), skill.Description);
    }

    [TestMethod]
    public void DescriptionOfThreeHundredCharsIsAccepted()
    {
        var skill = new Skill { Description = new string('A', 300) };

        Assert.AreEqual(new string('A', 300), skill.Description);
    }

    [TestMethod]
    public void MissingCategoryThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Skill { Category = default });
    }

    [TestMethod]
    public void CategoryOutsideTheCatalogThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Skill { Category = (SkillCategory)99 });
    }

    [TestMethod]
    public void CategoryInTheCatalogIsAccepted()
    {
        var skill = new Skill { Category = SkillCategory.Vocal };

        Assert.AreEqual(SkillCategory.Vocal, skill.Category);
    }

    [TestMethod]
    public void DifficultyBelowOneThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Skill { Difficulty = 0 });
    }

    [TestMethod]
    public void DifficultyAboveFiveThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Skill { Difficulty = 6 });
    }

    [TestMethod]
    public void DifficultyOfOneIsAccepted()
    {
        var skill = new Skill { Difficulty = 1 };

        Assert.AreEqual(1, skill.Difficulty);
    }

    [TestMethod]
    public void DifficultyOfFiveIsAccepted()
    {
        var skill = new Skill { Difficulty = 5 };

        Assert.AreEqual(5, skill.Difficulty);
    }

    [TestMethod]
    public void NewSkillIsActive()
    {
        var skill = new Skill();

        Assert.IsTrue(skill.IsActive);
    }

    [TestMethod]
    public void DeactivateMakesSkillInactive()
    {
        var skill = new Skill();

        skill.Deactivate();

        Assert.IsFalse(skill.IsActive);
    }

    [TestMethod]
    public void ActivateMakesInactiveSkillActiveAgain()
    {
        var skill = new Skill();
        skill.Deactivate();

        skill.Activate();

        Assert.IsTrue(skill.IsActive);
    }
}