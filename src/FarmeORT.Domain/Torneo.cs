namespace FarmeORT.Domain;

using FarmeORT.Exceptions;

public class Torneo
{
    private string _nombre;
    private string _codigo;
    
    public string Nombre
    {
        get => _nombre; 
        set {
            if (String.IsNullOrWhiteSpace(value))
            {
                throw new DomainException("El nombre no puede ser vacio");
            }
            else if (value.Length < 5 ||  value.Length > 60)
            {
                throw new DomainException("El nombre debe contener entre 5 y 60 caracteres.");
            }
            else
            {
                _nombre = value;
            }
        }
            
    }
    public string Codigo
    {
        get => _codigo;
        set
        {
            if (String.IsNullOrWhiteSpace(value))
            {
                throw new DomainException("El nombre no puede ser vacio");
            }
            else if (!value.All(char.IsLetterOrDigit))
            {
                throw new DomainException("El código del torneo debe ser alfanumérico.");
            }
            else if (value.Length < 5 ||  value.Length > 60)
            {
                throw new DomainException("El nombre debe contener entre 5 y 60 caracteres.");
            }
            else
            {
                _codigo = value;
            }
        } 
    }
    public int IdTorneo { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public Estado Estado { get; set; }
    public int OrganizadorId  { get; set; }
    public uint Cupos  { get; set; }
    public List<int> ListaIdsSkillsObligatorias { get; set; }
    public List<Inscripcion>  Inscripciones { get; set; }
    public List<Ronda> Rondas { get; set; }
    public int IdCampeon { get; set; }
    
    
}

