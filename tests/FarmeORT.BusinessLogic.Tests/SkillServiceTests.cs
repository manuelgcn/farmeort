using System.Linq.Expressions;

using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class SkillServiceTests
{
    private readonly Mock<ISkillRepository> repository = new();
    private readonly Mock<ITransactionRunner> transactions = new();
    private readonly Mock<IAuditLogger> auditLogger = new();
    private readonly SkillService service;

    public SkillServiceTests()
    {
        transactions.Setup(t => t.Execute(It.IsAny<Func<Skill>>())).Returns((Func<Skill> operation) => operation());
        service = new SkillService(repository.Object, transactions.Object, auditLogger.Object);
    }

    [TestMethod]
    public void CreateAddsSkillToRepository()
    {
        var skill = AuraFarmingSkill();
        StoreAddedSkills();

        var createdSkill = service.Create(AuraFarmingCreation(), Administrator(), null);

        Assert.AreEqual(skill.Code, createdSkill.Code);
        repository.Verify(r => r.Add(createdSkill), Times.Once);
    }

    [TestMethod]
    public void CreateWithDuplicateCodeThrows()
    {
        repository.Setup(r => r.ExistsByCode("AURA01", null)).Returns(true);

        Assert.ThrowsExactly<SkillCodeAlreadyExistsException>(() => service.Create(AuraFarmingCreation(), Administrator(), null));
        repository.Verify(r => r.Add(It.IsAny<Skill>()), Times.Never);
    }

    [TestMethod]
    public void CreateWithValuesAddsAnActiveSkillBuiltFromThem()
    {
        StoreAddedSkills();

        var created = service.Create(AuraFarmingCreation(), Administrator(), "Json");

        Assert.AreEqual("AURA01", created.Code);
        Assert.AreEqual("Aura farming", created.Name);
        Assert.AreEqual(SkillCategory.Gestual, created.Category);
        Assert.AreEqual(3, created.Difficulty);
        Assert.IsTrue(created.IsActive);
        repository.Verify(r => r.Add(created), Times.Once);
    }

    [TestMethod]
    public void CreateWithValuesRecordsOneAuditLogNamingTheImporter()
    {
        StoreAddedSkills();
        var responsible = Administrator();

        service.Create(AuraFarmingCreation(), responsible, "Json");

        auditLogger.Verify(
            l => l.Record(AuditEntityType.Skill, 1, "Se importó la skill 'AURA01' con el importador 'Json'.", responsible),
            Times.Once);
    }

    [TestMethod]
    public void CreateWithValuesWithoutImporterDescribesAManualCreation()
    {
        StoreAddedSkills();
        var responsible = Administrator();

        service.Create(AuraFarmingCreation(), responsible, importerName: null);

        auditLogger.Verify(l => l.Record(AuditEntityType.Skill, 1, "Se creó la skill 'AURA01'.", responsible), Times.Once);
    }

    [TestMethod]
    public void CreateWithValuesAndDuplicateCodeThrowsWithoutAuditing()
    {
        repository.Setup(r => r.ExistsByCode("AURA01", null)).Returns(true);

        Assert.ThrowsExactly<SkillCodeAlreadyExistsException>(() => service.Create(AuraFarmingCreation(), Administrator(), "Json"));

        repository.Verify(r => r.Add(It.IsAny<Skill>()), Times.Never);
        auditLogger.Verify(l => l.Record(It.IsAny<AuditEntityType>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void CreateWithValuesSavesAndAuditsInsideOneTransaction()
    {
        var insideTransaction = false;
        transactions.Setup(t => t.Execute(It.IsAny<Func<Skill>>())).Returns((Func<Skill> operation) =>
        {
            insideTransaction = true;
            var result = operation();
            insideTransaction = false;
            return result;
        });
        StoreAddedSkills();
        var checkedInside = false;
        var auditedInside = false;
        repository.Setup(r => r.ExistsByCode("AURA01", null)).Callback(() => checkedInside = insideTransaction).Returns(false);
        auditLogger
            .Setup(l => l.Record(AuditEntityType.Skill, 1, It.IsAny<string>(), It.IsAny<User>()))
            .Callback(() => auditedInside = insideTransaction);

        service.Create(AuraFarmingCreation(), Administrator(), "Json");

        Assert.IsTrue(checkedInside);
        Assert.IsTrue(auditedInside);
        transactions.Verify(t => t.Execute(It.IsAny<Func<Skill>>()), Times.Once);
    }

    [TestMethod]
    public void CreateWithInvalidValuesThrowsTheDomainReasonWithoutSaving()
    {
        var invalid = AuraFarmingCreation() with { Difficulty = null };

        var exception = Assert.ThrowsExactly<ValidationException>(() => service.Create(invalid, Administrator(), "Json"));

        StringAssert.Contains(exception.Message, "dificultad");
        repository.Verify(r => r.Add(It.IsAny<Skill>()), Times.Never);
        auditLogger.Verify(l => l.Record(It.IsAny<AuditEntityType>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<User>()), Times.Never);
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

    [TestMethod]
    public void UpdateReplacesAttributesOfStoredSkill()
    {
        var storedSkill = AuraFarmingSkill();
        repository.Setup(r => r.GetById(1)).Returns(storedSkill);

        var updatedSkill = service.Update(1, MewingSkill(), Administrator());

        Assert.AreSame(storedSkill, updatedSkill);
        Assert.AreEqual("MEWING7", updatedSkill.Code);
        Assert.AreEqual("Mewing", updatedSkill.Name);
        Assert.AreEqual("Apretar la lengua contra el paladar en silencio", updatedSkill.Description);
        Assert.AreEqual(SkillCategory.Meme, updatedSkill.Category);
        Assert.AreEqual(5, updatedSkill.Difficulty);
        repository.Verify(r => r.Update(storedSkill), Times.Once);
    }

    [TestMethod]
    public void UpdateOfMissingSkillThrows()
    {
        Assert.ThrowsExactly<SkillNotFoundException>(() => service.Update(9999, MewingSkill(), Administrator()));
    }

    [TestMethod]
    public void UpdateWithCodeOfAnotherSkillThrows()
    {
        repository.Setup(r => r.GetById(1)).Returns(AuraFarmingSkill());
        repository.Setup(r => r.ExistsByCode("MEWING7", It.IsAny<int?>())).Returns(true);

        Assert.ThrowsExactly<SkillCodeAlreadyExistsException>(() => service.Update(1, MewingSkill(), Administrator()));
        repository.Verify(r => r.Update(It.IsAny<Skill>()), Times.Never);
    }

    [TestMethod]
    public void UpdateKeepingOwnCodeDoesNotConflict()
    {
        var storedSkill = AuraFarmingSkill();
        repository.Setup(r => r.GetById(1)).Returns(storedSkill);
        repository.Setup(r => r.ExistsByCode("AURA01", null)).Returns(true);
        repository.Setup(r => r.ExistsByCode("AURA01", 1)).Returns(false);
        var changes = AuraFarmingSkill();
        changes.Name = "Aura farming extremo";

        var updatedSkill = service.Update(1, changes, Administrator());

        Assert.AreEqual("Aura farming extremo", updatedSkill.Name);
        repository.Verify(r => r.Update(storedSkill), Times.Once);
    }

    [TestMethod]
    public void UpdateKeepsActiveStateOfStoredSkill()
    {
        var storedSkill = AuraFarmingSkill();
        storedSkill.Deactivate();
        repository.Setup(r => r.GetById(1)).Returns(storedSkill);

        var updatedSkill = service.Update(1, MewingSkill(), Administrator());

        Assert.IsFalse(updatedSkill.IsActive);
    }

    [TestMethod]
    public void DeactivatingSkillOnlyChangesItsState()
    {
        var storedSkill = AuraFarmingSkill();
        repository.Setup(r => r.GetById(1)).Returns(storedSkill);

        var deactivatedSkill = service.SetActive(1, isActive: false, Administrator());

        Assert.AreSame(storedSkill, deactivatedSkill);
        Assert.IsFalse(deactivatedSkill.IsActive);
        repository.Verify(r => r.GetById(1), Times.Once);
        repository.Verify(r => r.Update(storedSkill), Times.Once);
        repository.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void ActivatingInactiveSkillReactivatesIt()
    {
        var storedSkill = AuraFarmingSkill();
        storedSkill.Deactivate();
        repository.Setup(r => r.GetById(1)).Returns(storedSkill);

        var activatedSkill = service.SetActive(1, isActive: true, Administrator());

        Assert.IsTrue(activatedSkill.IsActive);
        repository.Verify(r => r.Update(storedSkill), Times.Once);
    }

    [TestMethod]
    public void SetActiveOfMissingSkillThrows()
    {
        Assert.ThrowsExactly<SkillNotFoundException>(() => service.SetActive(9999, isActive: false, Administrator()));
    }

    [TestMethod]
    public void GetAllWithoutFiltersReturnsWholeCatalog()
    {
        var auraFarming = AuraFarmingSkill();
        var mewing = MewingSkill();
        StubCatalog(auraFarming, mewing);

        var skills = service.GetAll(new SkillFilter());

        CollectionAssert.AreEquivalent(new[] { auraFarming, mewing }, skills.ToList());
    }

    [TestMethod]
    public void GetAllFiltersByActiveState()
    {
        var activeSkill = AuraFarmingSkill();
        var inactiveSkill = MewingSkill();
        inactiveSkill.Deactivate();
        StubCatalog(activeSkill, inactiveSkill);

        var skills = service.GetAll(new SkillFilter(IsActive: true));

        CollectionAssert.AreEqual(new[] { activeSkill }, skills.ToList());
    }

    [TestMethod]
    public void GetAllFiltersByCategory()
    {
        var gestualSkill = AuraFarmingSkill();
        StubCatalog(gestualSkill, MewingSkill());

        var skills = service.GetAll(new SkillFilter(Category: SkillCategory.Gestual));

        CollectionAssert.AreEqual(new[] { gestualSkill }, skills.ToList());
    }

    [TestMethod]
    public void UpdateRecordsChangedValuesBeforeAndAfterWithResponsibleActor()
    {
        var stored = AuraFarmingSkill();
        stored.Id = 9;
        repository.Setup(r => r.GetById(9)).Returns(stored);
        var actor = Administrator();
        service.Update(9, MewingSkill(), actor);
        auditLogger.Verify(l => l.Record(AuditEntityType.Skill, 9,
            "Se modificó la skill: Código: 'AURA01' → 'MEWING7'; Nombre: 'Aura farming' → 'Mewing'; Descripción: 'Posar con calma absoluta mientras todo explota' → 'Apretar la lengua contra el paladar en silencio'; Categoría: 'Gestual' → 'Meme'; Dificultad: '3' → '5'.", actor), Times.Once);
    }

    [TestMethod]
    public void GetAllFiltersByDifficulty()
    {
        var hardestSkill = MewingSkill();
        StubCatalog(AuraFarmingSkill(), hardestSkill);

        var skills = service.GetAll(new SkillFilter(Difficulty: 5));

        CollectionAssert.AreEqual(new[] { hardestSkill }, skills.ToList());
    }

    [TestMethod]
    public void GetAllFiltersByPartialNameIgnoringCase()
    {
        var auraFarming = AuraFarmingSkill();
        StubCatalog(auraFarming, MewingSkill());

        var skills = service.GetAll(new SkillFilter(Name: "aURa"));

        CollectionAssert.AreEqual(new[] { auraFarming }, skills.ToList());
    }

    private void StubCatalog(params Skill[] catalog)
    {
        repository.Setup(r => r.GetAll(It.IsAny<Expression<Func<Skill, bool>>>()))
            .Returns((Expression<Func<Skill, bool>> predicate) => catalog.Where(predicate.Compile()));
    }

    [TestMethod]
    public void DeactivationRecordsOneEffectiveTransition()
    {
        var skill = AuraFarmingSkill();
        skill.Id = 9;
        repository.Setup(r => r.GetById(9)).Returns(skill);
        var actor = Administrator();
        service.SetActive(9, false, actor);
        auditLogger.Verify(l => l.Record(AuditEntityType.Skill, 9, "Se cambió el estado de la skill: Activa → Inactiva.", actor), Times.Once);
    }

    private void StoreAddedSkills() =>
        repository.Setup(r => r.Add(It.IsAny<Skill>())).Returns((Skill skill) =>
        {
            skill.Id = 1;
            return skill;
        });

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void RepeatedStateRequestsAreSuccessfulWithoutDuplicateAudit(bool active)
    {
        var skill = AuraFarmingSkill();
        skill.Id = 9;
        repository.Setup(r => r.GetById(9)).Returns(skill);
        var actor = Administrator();
        if (active) skill.Deactivate();
        service.SetActive(9, active, actor);
        service.SetActive(9, active, actor);
        auditLogger.Verify(l => l.Record(AuditEntityType.Skill, 9, It.IsAny<string>(), actor), Times.Once);
        Assert.AreEqual(active, skill.IsActive);
    }

    [TestMethod]
    public void UnchangedUpdateSucceedsWithoutInventingAnAuditEvent()
    {
        var skill = AuraFarmingSkill();
        repository.Setup(r => r.GetById(9)).Returns(skill);
        Assert.AreSame(skill, service.Update(9, AuraFarmingSkill(), Administrator()));
        auditLogger.VerifyNoOtherCalls();
    }

    private static SkillCreation AuraFarmingCreation() =>
        new("AURA01", "Aura farming", "Posar con calma absoluta mientras todo explota", SkillCategory.Gestual, 3);

    private static User Administrator() =>
        new("Ada", "Admin", "ada@farmeort.local", "ada", "hash", new DateTime(1990, 1, 1), Role.Administrator) { Id = 7 };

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