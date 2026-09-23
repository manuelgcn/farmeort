using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class SkillServiceTests
{
    private readonly Mock<ISkillRepository> repository = new();
    private readonly SkillService service;

    public SkillServiceTests()
    {
        service = new SkillService(repository.Object);
    }

    [TestMethod]
    public void CreateAddsSkillToRepository()
    {
        var skill = AuraFarmingSkill();
        repository.Setup(r => r.Add(skill)).Returns(skill);

        var createdSkill = service.Create(skill);

        Assert.AreSame(skill, createdSkill);
        repository.Verify(r => r.Add(skill), Times.Once);
    }

    [TestMethod]
    public void CreateWithDuplicateCodeThrows()
    {
        repository.Setup(r => r.ExistsByCode("AURA01")).Returns(true);

        Assert.ThrowsExactly<SkillCodeAlreadyExistsException>(() => service.Create(AuraFarmingSkill()));
        repository.Verify(r => r.Add(It.IsAny<Skill>()), Times.Never);
    }

    [TestMethod]
    public void GetByIdReturnsStoredSkill()
    {
        var skill = AuraFarmingSkill();
        repository.Setup(r => r.GetById(1)).Returns(skill);

        var foundSkill = service.GetById(1);

        Assert.AreSame(skill, foundSkill);
    }

    [TestMethod]
    public void GetByIdOfMissingSkillThrows()
    {
        Assert.ThrowsExactly<SkillNotFoundException>(() => service.GetById(9999));
    }

    private static Skill AuraFarmingSkill() => new()
    {
        Code = "AURA01",
        Name = "Aura farming",
        Description = "Posar con calma absoluta mientras todo explota",
        Category = SkillCategory.Gestual,
        Difficulty = 3,
    };
}