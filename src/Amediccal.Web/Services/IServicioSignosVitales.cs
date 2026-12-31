using Amediccal.Web.Models;

namespace Amediccal.Web.Services;

public sealed record DatosSignosVitales(
    long IdAtencion,
    int? PresionSistolica,
    int? PresionDiastolica,
    int? FrecuenciaCardiaca,
    int? FrecuenciaRespiratoria,
    decimal? TemperaturaC,
    int? SaturacionO2,
    decimal? PesoKg,
    decimal? TallaCm,
    int? GlucosaMgdl,
    int? EscalaGlasgow,
    bool ConfirmaValoresInusuales);

public sealed record ResultadoRegistrarSignos(
    IReadOnlyList<string> Errores,
    IReadOnlyList<string> Avisos,
    long? IdConstantes);

public interface IServicioSignosVitales
{
    Task<ResultadoRegistrarSignos> RegistrarAsync(DatosSignosVitales datos, int idUsuario);
    Task<IReadOnlyList<ConstantesVitales>> ListarAsync(long idAtencion);
}