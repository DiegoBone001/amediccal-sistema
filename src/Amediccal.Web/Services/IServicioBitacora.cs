namespace Amediccal.Web.Services;

public interface IServicioBitacora
{
    /// <summary>
    /// Guarda un registro de auditoría. Si no se indica nombreActor se usa el
    /// usuario con sesión iniciada. Nunca se debe incluir claves ni datos
    /// clínicos en el detalle.
    /// </summary>
    Task RegistrarAsync(
        string accion,
        string entidad,
        long? idEntidad,
        string? detalle,
        string? nombreActor = null,
        int? idPaciente = null);
}