using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Tests;

public class RegistroIntentosFallidosTests
{
    private static DbContextOptions<AmediccalDbContext> PrepararBase()
    {
        var opciones = new DbContextOptionsBuilder<AmediccalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var contexto = new AmediccalDbContext(opciones);
        contexto.Roles.Add(new Rol { IdRol = 4, Nombre = "DOCTOR" });
        contexto.Usuarios.Add(new Usuario
        {
            NombreUsuario = "doctora",
            Correo = "doctora@ejemplo.com",
            ClaveHash = "hash",
            IdRol = 4,
            Activo = true
        });
        contexto.SaveChanges();

        return opciones;
    }

    [Fact]
    public async Task Dos_fallos_simultaneos_se_cuentan_los_dos()
    {
        var opciones = PrepararBase();
        var seguridad = new OpcionesSeguridad();
        var ahora = DateTime.Now;

        // Las dos peticiones leen al usuario antes de que cualquiera guarde.
        using var primera = new AmediccalDbContext(opciones);
        using var segunda = new AmediccalDbContext(opciones);
        var usuarioPrimera = await primera.Usuarios.SingleAsync();
        var usuarioSegunda = await segunda.Usuarios.SingleAsync();

        await RegistroIntentosFallidos.RegistrarFalloAsync(primera, usuarioPrimera, seguridad, ahora);
        await RegistroIntentosFallidos.RegistrarFalloAsync(segunda, usuarioSegunda, seguridad, ahora);

        using var lectura = new AmediccalDbContext(opciones);
        var usuario = await lectura.Usuarios.SingleAsync();
        Assert.Equal(2, usuario.IntentosFallidos);
    }

    [Fact]
    public async Task Fallos_simultaneos_que_llegan_al_limite_bloquean_la_cuenta()
    {
        var opciones = PrepararBase();
        var seguridad = new OpcionesSeguridad { MaxIntentosFallidos = 3 };
        var ahora = DateTime.Now;

        var contextos = Enumerable.Range(0, 3).Select(_ => new AmediccalDbContext(opciones)).ToList();
        try
        {
            var usuarios = new List<Usuario>();
            foreach (var contexto in contextos)
            {
                usuarios.Add(await contexto.Usuarios.SingleAsync());
            }

            for (var i = 0; i < contextos.Count; i++)
            {
                await RegistroIntentosFallidos.RegistrarFalloAsync(contextos[i], usuarios[i], seguridad, ahora);
            }
        }
        finally
        {
            contextos.ForEach(c => c.Dispose());
        }

        using var lectura = new AmediccalDbContext(opciones);
        var usuario = await lectura.Usuarios.SingleAsync();
        Assert.NotNull(usuario.BloqueadoHasta);
        Assert.Equal(0, usuario.IntentosFallidos);
    }
}
