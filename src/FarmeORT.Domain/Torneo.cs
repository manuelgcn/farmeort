namespace FarmeORT.Domain;

public class Torneo
{
    public string Nombre { get; set; }
    public string Codigo { get; set; }
    
    public int IdTorneo { get; set; } 
    
    //public DateTime FechaInicio { get; set; }
    //public DateTime FechaFin { get; set; }
    public Estado Estado  { get; set; }
    public int OrganizadorId { get; set; }
    public int Cupos { get; set; } 
    public List<int> SkillsObligatoriasIds { get; set; }
    //public List<Inscripcion> Inscripciones  { get; set; }
    //public  List<Batalla> Batallas  { get; set; }

    //public int IdCampeon { get; set; }

}

