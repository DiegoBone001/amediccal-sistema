using Amediccal.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Services;

public sealed class ServicioCambioClave : IServicioCambioClave
{
    private readonly AmediccalDbContext _contexto;
    private readonly IServicioClaves _claves;

    public ServicioCambioClave(AmediccalDbContext contexto, IServicioClaves claves)
    {
        _contexto = contexto;
        _claves = claves;
    }

    public async Task<IReadOnlyList<string>> CambiarClaveAsync(int idUsuario, string claveActual, string claveNueva)
    {
        var usuario = await _contexto.Usuarios
            .FirstOrDefaultAsync(u => u.IdUsuario == idUsuario && u.Activo);

        if (usuario is null)
        {
            return new[] { "No se encontró el usuario." };
        }

        if (string.IsNullOrEmpty(claveActual) || !_claves.Verificar(usuario, claveActual))
        {
            return new[] { "La clave actual no es correcta." };
        }

        var errores = ValidadorClaves.Validar(claveNueva, claveActual);
        if (errores.Count > 0)
        {
            return errores;
        }

        usuario.ClaveHash = _claves.GenerarHash(usuario, claveNueva);
        usuario.DebeCambiarClave = false;
        await _contexto.SaveChangesAsync();

        return Array.Empty<string>();
    }
}