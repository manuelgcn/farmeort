using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class SkillServiceTests
{
    [TestMethod]
    public void CreateAddsSkillToRepository()
    {
        var repository = new Mock<ISkillRepository>();
        var service = new SkillService(repository.Object);
        var skill = new Skill
        {
            Code = "AURA01",
            Name = "Aura farming",
            Description = "Posar con calma absoluta mientras todo explota",
            Category = SkillCategory.Gestual,
            Difficulty = 3,
        };
        repository.Setup(r => r.Add(skill)).Returns(skill);

        var createdSkill = service.Create(skill);

        Assert.AreSame(skill, createdSkill);
        repository.Verify(r => r.Add(skill), Times.Once);
    }

    [TestMethod]
    public void CreateWithDuplicateCodeThrows()
    {
        var repository = new Mock<ISkillRepository>();
        var service = new SkillService(repository.Object);
        var skill = new Skill
        {
            Code = "AURA01",
            Name = "Aura farming",
            Description = "Posar con calma absoluta mientras todo explota",
            Category = SkillCategory.Gestual,
            Difficulty = 3,
        };
        repository.Setup(r => r.ExistsByCode("AURA01")).Returns(true);

        Assert.ThrowsExactly<SkillCodeAlreadyExistsException>(() => service.Create(skill));
        repository.Verify(r => r.Add(It.IsAny<Skill>()), Times.Never);
    }
}