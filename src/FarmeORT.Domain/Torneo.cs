using System.Numerics;

namespace FarmeORT.Domain;

using FarmeORT.Exceptions;

public class Torneo
{
    private string _nombre;
    private string _codigo;
    private uint  _cupos;
    private List<int> _idsSkillsObligatorias;
    private List<Inscripcion> _inscripciones;
    private List<Ronda> _rondas;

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
            else if (value.Length < 5 ||  value.Length > 20)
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
    public uint Cupos
    {
        get => _cupos;
        set
        {
            if (value < 4 || value > 64)
            {
                throw new DomainException("Los cupos deben ser un valor entre 4 y 64");
            }
            else if (!BitOperations.IsPow2(value))
            {
                throw new DomainException("Los cupos deben ser un valor par");
            }
            else
            {
                _cupos = value;
            }
        }
    }
    public List<int> ListaIdsSkillsObligatorias
    {
        get => _idsSkillsObligatorias;
        set 
        {
            if (value.Count > 2)
            {
                throw new DomainException("La lista de skills obligatorias deben ser hasta 2 incluido.");
            }
            else
            {
                _idsSkillsObligatorias = value;
            }
        } 
}
    public List<Inscripcion>  Inscripciones { get => _inscripciones;
        set
        {
            if (value == null)
            {
                throw new DomainException("La lista de inscripciones no puede ser nula.");
            }
            else
            {
                _inscripciones = value;
            }
        }
    }
    public List<Ronda> Rondas
    {
        get => _rondas;
        set
        {
            if (value == null)
            {
                throw new DomainException("La lista de rondas no puede ser nula.");
            }
            else
            {
                _rondas = value;
            }
        }
        
    }
    public int IdCampeon { get; set; }
    
    
}

