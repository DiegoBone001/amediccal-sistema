namespace Amediccal.Web.Models;

/// <summary>Valores permitidos por el CHECK de seg.Bitacora.</summary>
public static class AccionesBitacora
{
    public const string Login = "LOGIN";
    public const string LoginFallido = "LOGIN_FALLIDO";
    public const string Creacion = "CREACION";
    public const string Modificacion = "MODIFICACION";
    public const string Consulta = "CONSULTA";
    public const string Anulacion = "ANULACION";

    public static readonly IReadOnlySet<string> Permitidas = new HashSet<string>
    {
        Login, LoginFallido, Creacion, Modificacion, Consulta, Anulacion
    };
}