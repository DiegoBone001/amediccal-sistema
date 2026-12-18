namespace Amediccal.Web.Services;

public interface IServicioCambioClave
{
    /// <summary>
    /// Cambia la clave del usuario. Devuelve la lista de errores;
    /// si la lista está vacía, el cambio se hizo.
    /// </summary>
    Task<IReadOnlyList<string>> CambiarClaveAsync(int idUsuario, string claveActual, string claveNueva);
}