using FarmeORT.Exceptions;
using FarmeORT.Models.EloRules;

namespace FarmeORT.WebApi.Tests.Models;

[TestClass]
public sealed class EloRuleModelsTests
{
    [TestMethod]
    public void RequestWithoutKFactorThrows()
    {
        var exception = Assert.ThrowsExactly<ValidationException>(() => new EloRuleRequest("Blitz", null).ToEntity());

        Assert.AreEqual("El factor K es requerido: kFactor.", exception.Message);
    }
}
