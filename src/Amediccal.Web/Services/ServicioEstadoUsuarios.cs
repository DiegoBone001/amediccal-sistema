using Amediccal.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Services;

public sealed class ServicioEstadoUsuarios : IServicioEstadoUsuarios
{
    private readonly AmediccalDbContext _contexto;

    public ServicioEstadoUsuarios(AmediccalDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<string>> CambiarEstadoAsync(
        int idUsuario, bool activar, string? nombreUsuarioActual)
    {
        var usuario = await _contexto.Usuarios.FirstOrDefaultAsync(u => u.IdUsuario == idUsuario);
        if (usuario is null)
        {
            return new[] { "El usuario no existe." };
        }

        // Nadie puede desactivar su propia cuenta: así el administrador no se deja fuera del sistema.
        if (!activar && string.Equals(
                usuario.NombreUsuario, nombreUsuarioActual?.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return new[] { "No puedes desactivar tu propia cuenta." };
        }

        if (usuario.Activo != activar)
        {
            usuario.Activo = activar;
            await _contexto.SaveChangesAsync();
        }

        return Array.Empty<string>();
    }

    public async Task<IReadOnlyList<string>> DesbloquearAsync(int idUsuario)
    {
        var usuario = await _contexto.Usuarios.FirstOrDefaultAsync(u => u.IdUsuario == idUsuario);
        if (usuario is null)
        {
            return new[] { "El usuario no existe." };
        }

        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;
        await _contexto.SaveChangesAsync();

        return Array.Empty<string>();
    }
}