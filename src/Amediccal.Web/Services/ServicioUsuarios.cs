using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Services;

public sealed class ServicioUsuarios : IServicioUsuarios
{
    private readonly AmediccalDbContext _contexto;
    private readonly IServicioClaves _claves;

    public ServicioUsuarios(AmediccalDbContext contexto, IServicioClaves claves)
    {
        _contexto = contexto;
        _claves = claves;
    }

    public async Task<IReadOnlyList<string>> CrearAsync(
        string nombreUsuario, string correo, byte idRol, string claveTemporal)
    {
        var nombre = (nombreUsuario ?? string.Empty).Trim();
        var email = (correo ?? string.Empty).Trim();
        var errores = new List<string>();

        if (nombre.Length == 0)
        {
            errores.Add("El nombre de usuario es obligatorio.");
        }

        if (email.Length == 0)
        {
            errores.Add("El correo es obligatorio.");
        }

        errores.AddRange(ValidadorClaves.Validar(claveTemporal));
        if (errores.Count > 0)
        {
            return errores;
        }

        if (!await _contexto.Roles.AnyAsync(r => r.IdRol == idRol))
        {
            errores.Add("El rol elegido no existe.");
        }

        if (await _contexto.Usuarios.AnyAsync(u => u.NombreUsuario == nombre))
        {
            errores.Add("Ya existe un usuario con ese nombre.");
        }

        if (await _contexto.Usuarios.AnyAsync(u => u.Correo == email))
        {
            errores.Add("Ya existe un usuario con ese correo.");
        }

        if (errores.Count > 0)
        {
            return errores;
        }

        var usuario = new Usuario
        {
            NombreUsuario = nombre,
            Correo = email,
            IdRol = idRol,
            DebeCambiarClave = true,
            Activo = true
        };
        usuario.ClaveHash = _claves.GenerarHash(usuario, claveTemporal);

        _contexto.Usuarios.Add(usuario);
        await _contexto.SaveChangesAsync();

        return Array.Empty<string>();
    }
}