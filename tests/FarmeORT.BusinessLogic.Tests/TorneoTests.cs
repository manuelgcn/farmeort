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
    
    [TestMethod]
    public void SetGetCodigoTorneo()
    {
        _torneo.Codigo = "F467B3TH4";
        Assert.AreEqual("f467b3th4", _torneo.Codigo.ToLower());
    }
    
    [TestMethod]
    public void SetGetIdTorneo()
    {
        _torneo.IdTorneo = 1;
        Assert.AreEqual(1, _torneo.IdTorneo);
    }
    
    [TestMethod]
    public void SetGet_FechaInicio_Correcto()
    {
        DateTime dia = new  DateTime(2026, 10, 23);
        _torneo.FechaInicio = new DateTime(2026, 10, 23);
        Assert.AreEqual(dia, _torneo.FechaInicio);
    }
    
    [TestMethod]
    public void SetGet_FechaFin_Correcto()
    {
        DateTime dia = new  DateTime(2026, 10, 23);
        _torneo.FechaFin = new DateTime(2026, 10, 23);
        Assert.AreEqual(dia, _torneo.FechaFin);
    }
    
    [TestMethod]
    public void SetGet_Estado_Correcto()
    {
        _torneo.Estado = Estado.EnCurso;
        Assert.AreEqual(Estado.EnCurso, _torneo.Estado);
    }
    
    [TestMethod]
    public void SetGet_OrganizadorId_Correcto()
    {
        _torneo.OrganizadorId = 5;
        Assert.AreEqual(5, _torneo.OrganizadorId);
    }
    
    [TestMethod]
    public void SetGet_Cupos_Correcto()
    {
        _torneo.Cupos = 8;
        Assert.AreEqual<uint>(8, _torneo.Cupos);
    }
    [TestMethod]
    public void SetGet_SkillsObligatoriasIds_Correcto()
    {
        var lista = new List<int> { 1, 3 };
        _torneo.ListaIdsSkillsObligatorias = lista;
        CollectionAssert.AreEquivalent(new List<int> { 1, 3 }, _torneo.ListaIdsSkillsObligatorias);
    }
    
    [TestMethod]
    public void SetGet_Inscripciones_Correcto()
    {
        var lista = new List<Inscripcion>();
        _torneo.Inscripciones = lista;
        Assert.AreSame(lista, _torneo.Inscripciones);
    }
    [TestMethod]
    public void SetGet_Rondas_Correcto()
    {
        var lista = new List<Ronda>();
        _torneo.Rondas = lista;
        Assert.AreSame(lista, _torneo.Rondas);
    }
    [TestMethod]
    public void SetGet_IdCampeon_Correcto()
    {
        _torneo.IdCampeon = 10;
        Assert.AreEqual(10, _torneo.IdCampeon);
    }
    
    [TestMethod]
    public void WhenNombreIsNullOrWithWhiteSpaces_NombreTorneo_ThrowException()
    {
        Assert.ThrowsExactly<DomainException>(() => _torneo.Nombre = "");
    }
    
    [TestMethod]
    public void NombreDeMenosDe5Caracteres_NombreTorneo_ThrowsException()
    {
        string prueba = "Torn";
        Assert.ThrowsExactly<DomainException>(() => _torneo.Nombre = prueba);
    }
    
    [TestMethod]
    public void NombreDeMasDe60Caracteres_NombreTorneo_ThrowsException()
    {
        string prueba = new string('a', 61);
        Assert.ThrowsExactly<DomainException>(() => _torneo.Nombre = prueba);
    }

    [TestMethod]
    public void WhenCodigoIsNullOrWithWhiteSpaces_CodigoTorneo_ThrowException()
    {
        Assert.ThrowsExactly<DomainException>(() => _torneo.Codigo = "");
    }
    
    [TestMethod]
    public void CodigoDeMenosDe5Caracteres_CodigoTorneo_ThrowsException()
    {
        string prueba = "F67";
        Assert.ThrowsExactly<DomainException>(() => _torneo.Codigo = prueba);
    }
    
    [TestMethod]
    public void CodigoDeMasDe20Caracteres_CodigoTorneo_ThrowsException()
    {
        string p1 = "F67";
        string p2 = new string('a', 18);
        string prueba = p1 + p2;
        Assert.ThrowsExactly<DomainException>(() => _torneo.Codigo = prueba);
    }
    [TestMethod]
    public void CodigoConCaracteresNoAlfanumericos_CodigoTorneo_ThrowsException()
    {
        Assert.ThrowsExactly<DomainException>(() => _torneo.Codigo = "F4@67B3TH4");
    }

    [TestMethod]
    public void CodigoConEspacioInterno_CodigoTorneo_ThrowsException()
    {
        Assert.ThrowsExactly<DomainException>(() => _torneo.Codigo = "F4 67B3TH4");
    }
    
    [TestMethod]
    public void CuposDeMenosDe4_CuposTorneo_ThrowsException()
    {
        // Potencia de 2 pero menor al mínimo (4).
        Assert.ThrowsExactly<DomainException>(() => _torneo.Cupos = 2);
    }
    [TestMethod]
    public void CuposDeMasDe64_CuposTorneo_ThrowsException() 
    {
             // Potencia de 2 pero mayor al máximo (64): caso trampa.
             Assert.ThrowsExactly<DomainException>(() => _torneo.Cupos = 128);
    }
    [TestMethod]
    public void CuposDeJugadoresImpares_CuposTorneo_ThrowsException()
    {
        // Dentro del rango pero no es potencia de 2.
        Assert.ThrowsExactly<DomainException>(() => _torneo.Cupos = 5);
    }
    
    [TestMethod]
    public void ListaIdsSkillsObligatoriasVacia_SetGet_Correcto()
    {
        var lista = new List<int>();
        _torneo.ListaIdsSkillsObligatorias = lista;
        CollectionAssert.AreEquivalent(lista, _torneo.ListaIdsSkillsObligatorias);
    }
    
    [TestMethod]
    public void ListaIdsSkillsObligatoriasCon3Elementos_ThrowsException()
    {
        var lista = new List<int> { 1, 3, 5 };
        Assert.ThrowsExactly<DomainException>(() => _torneo.ListaIdsSkillsObligatorias = lista);
    }
    
    [TestMethod]
    public void InscripcionesNull_ThrowsException()
    {
        Assert.ThrowsExactly<DomainException>(() => _torneo.Inscripciones = null!);
    }
    [TestMethod]
    public void RondasNull_ThrowsException()
    {
        Assert.ThrowsExactly<DomainException>(() => _torneo.Rondas = null!);
    }
    
}

