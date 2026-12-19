namespace Amediccal.Web.Services;

public interface IServicioUsuarios
{
    /// <summary>
    /// Crea un usuario con clave temporal. Devuelve la lista de errores;
    /// si está vacía, el usuario se creó.
    /// </summary>
    Task<IReadOnlyList<string>> CrearAsync(string nombreUsuario, string correo, byte idRol, string claveTemporal);
}