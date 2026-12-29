namespace Amediccal.Web.Models;

public class IngresoFormViewModel
{
    public int IdPaciente { get; set; }
    public string? NombrePaciente { get; set; }
    public string? Origen { get; set; } = "SIN_CITA";
    public string? FormaLlegada { get; set; } = "AMBULATORIO";
    public string? MotivoConsulta { get; set; }
    public string? FuenteInformacion { get; set; }
    public string? EntregaPaciente { get; set; }
    public string? TelefonoEntrega { get; set; }
    public string? EventoExterno { get; set; }
}