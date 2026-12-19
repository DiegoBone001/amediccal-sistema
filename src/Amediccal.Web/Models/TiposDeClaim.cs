namespace Amediccal.Web.Models;

public static class TiposDeClaim
{
    public const string DebeCambiarClave = "amediccal:debe_cambiar_clave";

    // Huella de la clave y el rol del usuario al iniciar sesión.
    // Si cualquiera de los dos cambia, la sesión deja de ser válida.
    public const string SelloSeguridad = "amediccal:sello";
}