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

        if (RegistroIntentosFallidos.EstaBloqueado(usuario, ahora))
        {
            return null;
        }

        if (!_claves.Verificar(usuario, clave))
        {
            await RegistroIntentosFallidos.RegistrarFalloAsync(_contexto, usuario, _opciones, ahora);

            // Si este fallo fue el que bloqueó la cuenta, queda constancia.
            if (RegistroIntentosFallidos.EstaBloqueado(usuario, ahora))
            {
                _contexto.Bitacoras.Add(new Bitacora
                {
                    IdUsuario = usuario.IdUsuario,
                    Accion = AccionesBitacora.LoginFallido,
                    Entidad = "Usuario",
                    IdEntidad = usuario.IdUsuario,
                    Detalle = "Cuenta bloqueada tras varios intentos fallidos.",
                    FechaHora = ahora
                });
                await _contexto.SaveChangesAsync();
            }

            return null;
        }

        await RegistroIntentosFallidos.GuardarAsync(_contexto, usuario, u =>
        {
            u.IntentosFallidos = 0;
            u.BloqueadoHasta = null;
            u.UltimoAcceso = ahora;
        });
        return usuario;
    }
}