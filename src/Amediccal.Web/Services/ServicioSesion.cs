using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Services;

public sealed class ServicioSesion : IServicioSesion
{
    private readonly AmediccalDbContext _contexto;

    public ServicioSesion(AmediccalDbContext contexto)
    {
        _contexto = contexto;
    }

    /// <summary>
    /// Huella corta de la clave (su hash) y el rol. No permite recuperar la clave.
    /// </summary>
    public static string CalcularSello(Usuario usuario) =>
        CalcularSello(usuario.ClaveHash, usuario.IdRol);

    private static string CalcularSello(string claveHash, byte idRol)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{idRol}|{claveHash}"));
        return Convert.ToBase64String(bytes, 0, 16);
    }

    public async Task<bool> EsValidaAsync(ClaimsPrincipal? principal)
    {
        if (principal?.Identity?.IsAuthenticated != true ||
            !int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var idUsuario))
        {
            return false;
        }

        var selloSesion = principal.FindFirstValue(TiposDeClaim.SelloSeguridad);
        if (string.IsNullOrEmpty(selloSesion))
        {
            return false;
        }

        var selloActual = await ObtenerSelloAsync(idUsuario);
        return selloActual is not null && selloActual == selloSesion;
    }

    public async Task<string?> ObtenerSelloAsync(int idUsuario)
    {
        var datos = await _contexto.Usuarios
            .AsNoTracking()
            .Where(u => u.IdUsuario == idUsuario && u.Activo)
            .Select(u => new { u.ClaveHash, u.IdRol })
            .FirstOrDefaultAsync();

        return datos is null ? null : CalcularSello(datos.ClaveHash, datos.IdRol);
    }
}
