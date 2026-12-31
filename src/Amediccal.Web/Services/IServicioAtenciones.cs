namespace Amediccal.Web.Services;

public sealed record DatosIngreso(
    int IdPaciente,
    string? Origen,
    string? FormaLlegada,
    string? MotivoConsulta,
    string? FuenteInformacion,
    string? EntregaPaciente,
    string? TelefonoEntrega,
    string? EventoExterno);

public sealed record ResultadoAbrirAtencion(IReadOnlyList<string> Errores, long? IdAtencion);

public interface IServicioAtenciones
{
    Task<ResultadoAbrirAtencion> AbrirAsync(DatosIngreso datos, int idUsuario);
    Task<ResumenAtencion?> ObtenerAsync(long idAtencion);
    Task<ResumenAtencion?> ObtenerAbiertaHoyAsync(int idPaciente);
}
public sealed record ResumenAtencion(
    long IdAtencion, int IdPaciente, string NombrePaciente, DateTime IngresoEn, bool Abierta);