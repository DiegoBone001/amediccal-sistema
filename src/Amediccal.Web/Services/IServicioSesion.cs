using System.Security.Claims;

namespace Amediccal.Web.Services;

public interface IServicioSesion
{
    /// <summary>
    /// Indica si la sesión sigue siendo válida: el usuario existe, está activo
    /// y su clave y rol no cambiaron desde que inició sesión.
    /// </summary>
    Task<bool> EsValidaAsync(ClaimsPrincipal? principal);

    /// <summary>Sello actual del usuario, o null si no existe o está inactivo.</summary>
    Task<string?> ObtenerSelloAsync(int idUsuario);
}
