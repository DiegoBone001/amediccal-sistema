using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Amediccal.Web.Tests;

public class BloqueoPorIntentosTests
{
    private static ServicioAutenticacion Preparar(out AmediccalDbContext contexto)
    {
        var opciones = new DbContextOptionsBuilder<AmediccalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        contexto = new AmediccalDbContext(opciones);
        var claves = new ServicioClaves();

        contexto.Roles.Add(new Rol { IdRol = 4, Nombre = "DOCTOR" });

        var usuario = new Usuario { NombreUsuario = "doctora", Correo = "doctora@ejemplo.com", IdRol = 4, Activo = true };
        usuario.ClaveHash = claves.GenerarHash(usuario, "Clave_Valida1");

        contexto.Usuarios.Add(usuario);
        contexto.SaveChanges();

        return new ServicioAutenticacion(contexto, claves, Options.Create(new OpcionesSeguridad()));
    }

    [Fact]
    public async Task Una_clave_incorrecta_suma_un_intento_fallido()
    {
        var servicio = Preparar(out var contexto);
        using (contexto)
        {
            await servicio.ValidarCredencialesAsync("doctora", "Clave_Mala9");

            var usuario = await contexto.Usuarios.SingleAsync(u => u.NombreUsuario == "doctora");
            Assert.Equal(1, usuario.IntentosFallidos);
            Assert.Null(usuario.BloqueadoHasta);
        }
    }

    [Fact]
    public async Task Al_quinto_intento_fallido_la_cuenta_se_bloquea()
    {
        var servicio = Preparar(out var contexto);
        using (contexto)
        {
            for (var i = 0; i < 5; i++)
            {
                await servicio.ValidarCredencialesAsync("doctora", "Clave_Mala9");
            }

            var usuario = await contexto.Usuarios.SingleAsync(u => u.NombreUsuario == "doctora");
            Assert.NotNull(usuario.BloqueadoHasta);
            Assert.True(usuario.BloqueadoHasta > DateTime.Now);
            Assert.Equal(0, usuario.IntentosFallidos);
        }
    }

    [Fact]
    public async Task Una_cuenta_bloqueada_no_entra_aunque_la_clave_sea_correcta()
    {
        var servicio = Preparar(out var contexto);
        using (contexto)
        {
            for (var i = 0; i < 5; i++)
            {
                await servicio.ValidarCredencialesAsync("doctora", "Clave_Mala9");
            }

            Assert.Null(await servicio.ValidarCredencialesAsync("doctora", "Clave_Valida1"));
        }
    }

    [Fact]
    public async Task Un_ingreso_correcto_reinicia_los_intentos_fallidos()
    {
        var servicio = Preparar(out var contexto);
        using (contexto)
        {
            await servicio.ValidarCredencialesAsync("doctora", "Clave_Mala9");
            await servicio.ValidarCredencialesAsync("doctora", "Clave_Mala9");

            var usuario = await servicio.ValidarCredencialesAsync("doctora", "Clave_Valida1");

            Assert.NotNull(usuario);
            Assert.Equal(0, usuario!.IntentosFallidos);
        }
    }
}