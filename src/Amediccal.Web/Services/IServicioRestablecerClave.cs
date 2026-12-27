namespace Amediccal.Web.Services;

public sealed record ResultadoRestablecer(
    IReadOnlyList<string> Errores,
    string? NombreUsuario,
    string? ClaveTemporal);

public interface IServicioRestablecerClave
{
    /// <summary>
    /// Genera una clave temporal para el usuario, lo obliga a cambiarla en el
    /// próximo ingreso y quita cualquier bloqueo. La clave solo se devuelve aquí.
    /// </summary>
    Task<ResultadoRestablecer> RestablecerAsync(int idUsuario, string? nombreUsuarioActual);
}