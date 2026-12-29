using Amediccal.Web.Models;

namespace Amediccal.Web.Services;

public sealed record DatosPaciente(
    string? TipoIdentificacion,
    string? Identificacion,
    string? Apellidos,
    string? Nombres,
    DateOnly? FechaNacimiento,
    string? Sexo,
    string? TipoSangre,
    string? EstadoCivil,
    string? Telefono,
    string? Correo,
    string? Direccion);

public sealed record ResultadoCrearPaciente(IReadOnlyList<string> Errores, int? IdPaciente);

public interface IServicioPacientes
{
    Task<ResultadoCrearPaciente> CrearAsync(DatosPaciente datos);
    Task<IReadOnlyList<Paciente>> BuscarAsync(string? texto);
    Task<Paciente?> ObtenerAsync(int idPaciente);
    Task<int?> ObtenerIdPorIdentificacionAsync(string? tipo, string? identificacion);
}