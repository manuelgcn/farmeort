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

    [TestMethod]
    public void GetAllReturnsOnlySkillsMatchingPredicate()
    {
        using var database = new RepositoryDatabase();
        var active = RepositoryDatabase.Skill();
        var inactive = RepositoryDatabase.Skill("AURA02");
        inactive.Deactivate();
        using (var context = database.NewContext())
        {
            context.AddRange(active, inactive);
            context.SaveChanges();
        }

        using var read = database.NewContext();
        var skills = new SkillRepository(read).GetAll(skill => skill.IsActive).ToArray();
        CollectionAssert.AreEqual(new[] { active.Code }, skills.Select(skill => skill.Code).ToArray());
    }

    [TestMethod]
    public void UpdatePersistsChangesOfDetachedSkill()
    {
        using var database = new RepositoryDatabase();
        var skill = RepositoryDatabase.Skill();
        using (var context = database.NewContext())
        {
            new SkillRepository(context).Add(skill);
        }

        skill.Deactivate();
        using (var context = database.NewContext())
        {
            new SkillRepository(context).Update(skill);
        }

        using var read = database.NewContext();
        Assert.IsFalse(new SkillRepository(read).GetById(skill.Id)!.IsActive);
    }

    [TestMethod]
    public void ExistsByCodeIgnoresCaseAndExcludedSkill()
    {
        using var database = new RepositoryDatabase();
        var skill = RepositoryDatabase.Skill();
        using (var context = database.NewContext())
        {
            new SkillRepository(context).Add(skill);
        }

        using var read = database.NewContext();
        var repository = new SkillRepository(read);
        Assert.IsTrue(repository.ExistsByCode("aura01"));
        Assert.IsFalse(repository.ExistsByCode("AURA01", excludeSkillId: skill.Id));
        Assert.IsFalse(repository.ExistsByCode("AURA02"));
    }

    // Simula dos pedidos simultáneos que pasaron el chequeo del servicio: el índice único rechaza el segundo.
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void WriteOfCodeSavedConcurrentlyThrowsCodeAlreadyExists(bool update)
    {
        using var database = new RepositoryDatabase();
        var other = RepositoryDatabase.Skill("AURA02");
        using (var context = database.NewContext())
        {
            new SkillRepository(context).Add(RepositoryDatabase.Skill());
            if (update)
            {
                new SkillRepository(context).Add(other);
            }
        }

        using var write = database.NewContext();
        var repository = new SkillRepository(write);
        if (update)
        {
            other.Code = "AURA01";
        }

        var error = Assert.ThrowsExactly<FarmeORT.Exceptions.SkillCodeAlreadyExistsException>(() =>
        {
            if (update)
            {
                repository.Update(other);
            }
            else
            {
                repository.Add(RepositoryDatabase.Skill());
            }
        });
        Assert.AreEqual("Ya existe una skill con el código 'AURA01'.", error.Message);
    }
}