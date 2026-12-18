using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Amediccal.Web.Services;

public sealed class ServicioAutenticacion : IServicioAutenticacion
{
    private readonly AmediccalDbContext _contexto;
    private readonly IServicioClaves _claves;
    private readonly OpcionesSeguridad _opciones;

    public ServicioAutenticacion(
        AmediccalDbContext contexto,
        IServicioClaves claves,
        IOptions<OpcionesSeguridad> opciones)
    {
        _contexto = contexto;
        _claves = claves;
        _opciones = opciones.Value;
    }

    public async Task<Usuario?> ValidarCredencialesAsync(string nombreUsuario, string clave)
    {
        if (string.IsNullOrWhiteSpace(nombreUsuario) || string.IsNullOrWhiteSpace(clave))
        {
            return null;
        }

        var nombre = nombreUsuario.Trim();
        var usuario = await _contexto.Usuarios
            .Include(u => u.Rol)
            .FirstOrDefaultAsync(u => u.NombreUsuario == nombre);

        if (usuario is null || !usuario.Activo)
        {
            return null;
        }

        var ahora = DateTime.Now;

        if (usuario.BloqueadoHasta is not null && usuario.BloqueadoHasta > ahora)
        {
            return null;
        }

        if (!_claves.Verificar(usuario, clave))
        {
            usuario.IntentosFallidos++;

            if (usuario.IntentosFallidos >= _opciones.MaxIntentosFallidos)
            {
                usuario.BloqueadoHasta = ahora.AddMinutes(_opciones.MinutosBloqueo);
                usuario.IntentosFallidos = 0;
            }

            await _contexto.SaveChangesAsync();
            return null;
        }

        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;
        usuario.UltimoAcceso = ahora;
        await _contexto.SaveChangesAsync();
        return usuario;
    }
}