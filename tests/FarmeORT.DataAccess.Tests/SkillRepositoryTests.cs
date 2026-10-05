namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class SkillRepositoryTests
{
    [TestMethod]
    public void AddedSkillIsReadBackFromAnotherContext()
    {
        using var database = new RepositoryDatabase();
        var skill = RepositoryDatabase.Skill();
        using (var context = database.NewContext())
        {
            Assert.AreSame(skill, new SkillRepository(context).Add(skill));
        }

        using var read = database.NewContext();
        var saved = new SkillRepository(read).GetById(skill.Id)!;
        Assert.AreNotEqual(0, skill.Id);
        Assert.AreEqual(skill.Code, saved.Code);
        Assert.AreEqual(skill.Category, saved.Category);
        Assert.IsNull(new SkillRepository(read).GetById(int.MaxValue));
    }
}
