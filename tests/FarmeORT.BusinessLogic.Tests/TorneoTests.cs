namespace FarmeORT.BusinessLogic.Tests;
using Domain;
using Exceptions;

[TestClass]
public class TorneoTests
{
    private Torneo _torneo;

    [TestInitialize]
    public void TestInitialize()
    {
        _torneo = new Torneo();
    }
    
    [TestMethod]
    public void SetGetNombreTorneo()
    {
        _torneo.Nombre = "FarTorneoMeo 67 muy cold para bethas";
        Assert.AreEqual("fartorneomeo 67 muy cold para bethas", _torneo.Nombre.ToLower());
    }
}