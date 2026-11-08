using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Skills;

namespace FarmeORT.WebApi.Tests.Models;

[TestClass]
public sealed class SkillRequestTests
{
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void CreationMappingPreservesValuesIncludingMissingFields(bool missing)
    {
        var request = missing
            ? new SkillRequest(null, null, null, null, null)
            : new SkillRequest("CODE1", "Nombre", "Descripción de la habilidad", SkillCategory.Gestual, 3);

        Assert.AreEqual(new SkillCreation(request.Code, request.Name, request.Description, request.Category, request.Difficulty), request.ToCreation());
    }
}

