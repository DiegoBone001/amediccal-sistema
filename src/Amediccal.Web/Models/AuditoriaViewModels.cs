namespace Amediccal.Web.Models;

public class AuditoriaFilaViewModel
{
    public long IdBitacora { get; set; }
    public DateTime FechaHora { get; set; }
    public string? Actor { get; set; }
    public string Accion { get; set; } = string.Empty;
    public string Entidad { get; set; } = string.Empty;
    public string? Afectado { get; set; }
    public string? Detalle { get; set; }
    public string? IpOrigen { get; set; }
}

public class AuditoriaViewModel
{
    public IReadOnlyList<AuditoriaFilaViewModel> Filas { get; set; } = Array.Empty<AuditoriaFilaViewModel>();
    public int Pagina { get; set; } = 1;
    public bool HayMas { get; set; }
}