namespace Amediccal.Web.Models;

public class SignosFormViewModel
{
    public long IdAtencion { get; set; }
    public int IdPaciente { get; set; }
    public string? NombrePaciente { get; set; }

    public int? PresionSistolica { get; set; }
    public int? PresionDiastolica { get; set; }
    public int? FrecuenciaCardiaca { get; set; }
    public int? FrecuenciaRespiratoria { get; set; }
    public string? TemperaturaC { get; set; }
    public int? SaturacionO2 { get; set; }
    public string? PesoKg { get; set; }
    public string? TallaCm { get; set; }
    public int? GlucosaMgdl { get; set; }
    public int? EscalaGlasgow { get; set; }

    public bool Confirmar { get; set; }
    public List<string> Avisos { get; set; } = new();
    public IReadOnlyList<ConstantesVitales> Anteriores { get; set; } = Array.Empty<ConstantesVitales>();
}