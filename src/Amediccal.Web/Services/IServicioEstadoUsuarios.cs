namespace Amediccal.Web.Services;

public interface IServicioEstadoUsuarios
{
    /// <summary>Activa o desactiva un usuario. Devuelve la lista de errores (vacía si todo salió bien).</summary>
    Task<IReadOnlyList<string>> CambiarEstadoAsync(int idUsuario, bool activar, string? nombreUsuarioActual);

    /// <summary>Quita el bloqueo y pone en cero los intentos fallidos.</summary>
    Task<IReadOnlyList<string>> DesbloquearAsync(int idUsuario);
}