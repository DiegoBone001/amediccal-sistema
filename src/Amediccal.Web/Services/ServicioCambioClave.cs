using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Amediccal.Web.Services;

public sealed class ServicioCambioClave : IServicioCambioClave
{
    private readonly AmediccalDbContext _contexto;
    private readonly IServicioClaves _claves;
    private readonly OpcionesSeguridad _opciones;

    public ServicioCambioClave(
        AmediccalDbContext contexto,
        IServicioClaves claves,
        IOptions<OpcionesSeguridad> opciones)
    {
        _contexto = contexto;
        _claves = claves;
        _opciones = opciones.Value;
    }

    public async Task<IReadOnlyList<string>> CambiarClaveAsync(int idUsuario, string claveActual, string claveNueva)
    {
        var usuario = await _contexto.Usuarios
            .FirstOrDefaultAsync(u => u.IdUsuario == idUsuario && u.Activo);

        if (usuario is null)
        {
            return new[] { "No se encontró el usuario." };
        }

        var ahora = DateTime.Now;
        if (RegistroIntentosFallidos.EstaBloqueado(usuario, ahora))
        {
            return new[] { "La cuenta está bloqueada temporalmente por intentos fallidos. Intenta más tarde." };
        }

        if (string.IsNullOrEmpty(claveActual) || !_claves.Verificar(usuario, claveActual))
        {
            // Cuenta como intento fallido, igual que en el inicio de sesión.
            await RegistroIntentosFallidos.RegistrarFalloAsync(_contexto, usuario, _opciones, ahora);
            return new[] { "La clave actual no es correcta." };
        }

        var errores = ValidadorClaves.Validar(claveNueva, claveActual);
        if (errores.Count > 0)
        {
            return errores;
        }

        var nuevoHash = _claves.GenerarHash(usuario, claveNueva);
        await RegistroIntentosFallidos.GuardarAsync(_contexto, usuario, u =>
        {
            u.ClaveHash = nuevoHash;
            u.DebeCambiarClave = false;
            u.IntentosFallidos = 0;
        });

        return Array.Empty<string>();
    }
}