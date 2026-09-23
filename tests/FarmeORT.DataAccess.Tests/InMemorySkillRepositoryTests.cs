using FarmeORT.Domain;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class InMemorySkillRepositoryTests
{
    private readonly InMemorySkillRepository repository = new();

    [TestMethod]
    public void AddAssignsConsecutiveIds()
    {
        var firstSkill = repository.Add(AuraFarmingSkill());
        var secondSkill = repository.Add(MewingSkill());

        Assert.AreEqual(1, firstSkill.Id);
        Assert.AreEqual(2, secondSkill.Id);
    }

    [TestMethod]
    public void GetByIdReturnsAddedSkill()
    {
        var addedSkill = repository.Add(AuraFarmingSkill());

        var foundSkill = repository.GetById(addedSkill.Id);

        Assert.AreSame(addedSkill, foundSkill);
    }

    [TestMethod]
    public void GetAllReturnsSkillsMatchingPredicate()
    {
        var memeSkill = repository.Add(MewingSkill());
        repository.Add(AuraFarmingSkill());

        var skills = repository.GetAll(skill => skill.Category == SkillCategory.Meme);

        CollectionAssert.AreEqual(new[] { memeSkill }, skills.ToList());
    }

    [TestMethod]
    public void ExistsByCodeOfAddedSkillIsTrue()
    {
        repository.Add(AuraFarmingSkill());

        Assert.IsTrue(repository.ExistsByCode("AURA01"));
    }

    [TestMethod]
    public void ExistsByCodeIgnoresCase()
    {
        repository.Add(AuraFarmingSkill());

        Assert.IsTrue(repository.ExistsByCode("aura01"));
    }

    [TestMethod]
    public void ExistsByCodeExcludingItsOwnSkillIsFalse()
    {
        var addedSkill = repository.Add(AuraFarmingSkill());

        Assert.IsFalse(repository.ExistsByCode("AURA01", excludeSkillId: addedSkill.Id));
    }

    [TestMethod]
    public void UpdatedSkillIsVisibleOnNextRead()
    {
        var addedSkill = repository.Add(AuraFarmingSkill());
        addedSkill.Deactivate();

        repository.Update(addedSkill);

        Assert.IsFalse(repository.GetById(addedSkill.Id)!.IsActive);
    }

    private static Skill AuraFarmingSkill() => new()
    {
        Code = "AURA01",
        Name = "Aura farming",
        Description = "Posar con calma absoluta mientras todo explota",
        Category = SkillCategory.Gestual,
        Difficulty = 3,
    };

    private static Skill MewingSkill() => new()
    {
        Code = "MEWING7",
        Name = "Mewing",
        Description = "Apretar la lengua contra el paladar en silencio",
        Category = SkillCategory.Meme,
        Difficulty = 5,
    };
}