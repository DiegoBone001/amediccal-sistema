namespace Amediccal.Web.Models;

public class PacienteFormViewModel
{
    public string? TipoIdentificacion { get; set; } = "CEDULA";
    public string? Identificacion { get; set; }
    public string? Apellidos { get; set; }
    public string? Nombres { get; set; }
    public DateTime? FechaNacimiento { get; set; }
    public string? Sexo { get; set; }
    public string? TipoSangre { get; set; }
    public string? EstadoCivil { get; set; }
    public string? Telefono { get; set; }
    public string? Correo { get; set; }
    public string? Direccion { get; set; }
}