using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Services;

public sealed class ServicioAutenticacion : IServicioAutenticacion
{
    private readonly AmediccalDbContext _contexto;
    private readonly IServicioClaves _claves;

    public ServicioAutenticacion(AmediccalDbContext contexto, IServicioClaves claves)
    {
        _contexto = contexto;
        _claves = claves;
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

        if (!_claves.Verificar(usuario, clave))
        {
            return null;
        }

        usuario.UltimoAcceso = DateTime.Now;
        await _contexto.SaveChangesAsync();
        return usuario;
    }
}