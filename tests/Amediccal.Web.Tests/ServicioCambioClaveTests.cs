using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Amediccal.Web.Tests;

public class ServicioCambioClaveTests
{
    private static ServicioCambioClave Preparar(
        out AmediccalDbContext contexto, out ServicioClaves claves, out Usuario usuario)
    {
        var opciones = new DbContextOptionsBuilder<AmediccalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        contexto = new AmediccalDbContext(opciones);
        claves = new ServicioClaves();

        contexto.Roles.Add(new Rol { IdRol = 4, Nombre = "DOCTOR" });

        usuario = new Usuario
        {
            NombreUsuario = "doctora",
            Correo = "doctora@ejemplo.com",
            IdRol = 4,
            Activo = true,
            DebeCambiarClave = true
        };
        usuario.ClaveHash = claves.GenerarHash(usuario, "Clave_Valida1");

        contexto.Usuarios.Add(usuario);
        contexto.SaveChanges();

        return new ServicioCambioClave(contexto, claves, Options.Create(new OpcionesSeguridad()));
    }

    [Fact]
    public async Task Un_cambio_correcto_guarda_la_clave_nueva_y_quita_la_obligacion()
    {
        var servicio = Preparar(out var contexto, out var claves, out var usuario);
        using (contexto)
        {
            var errores = await servicio.CambiarClaveAsync(usuario.IdUsuario, "Clave_Valida1", "Clave_Nueva26");

            Assert.Empty(errores);
            Assert.False(usuario.DebeCambiarClave);
            Assert.True(claves.Verificar(usuario, "Clave_Nueva26"));
            Assert.False(claves.Verificar(usuario, "Clave_Valida1"));
        }
    }

    [Fact]
    public async Task Si_la_clave_actual_es_incorrecta_no_se_cambia_nada()
    {
        var servicio = Preparar(out var contexto, out var claves, out var usuario);
        using (contexto)
        {
            var errores = await servicio.CambiarClaveAsync(usuario.IdUsuario, "Clave_Mala9", "Clave_Nueva26");

            Assert.Contains(errores, e => e.Contains("actual"));
            Assert.True(usuario.DebeCambiarClave);
            Assert.True(claves.Verificar(usuario, "Clave_Valida1"));
        }
    }

    [Fact]
    public async Task Una_clave_nueva_debil_se_rechaza_y_no_se_guarda()
    {
        var servicio = Preparar(out var contexto, out var claves, out var usuario);
        using (contexto)
        {
            var errores = await servicio.CambiarClaveAsync(usuario.IdUsuario, "Clave_Valida1", "corta");

            Assert.NotEmpty(errores);
            Assert.True(usuario.DebeCambiarClave);
            Assert.True(claves.Verificar(usuario, "Clave_Valida1"));
        }
    }

    [Fact]
    public async Task Una_clave_actual_incorrecta_suma_un_intento_fallido()
    {
        var servicio = Preparar(out var contexto, out _, out var usuario);
        using (contexto)
        {
            await servicio.CambiarClaveAsync(usuario.IdUsuario, "Clave_Mala9", "Clave_Nueva26");

            Assert.Equal(1, usuario.IntentosFallidos);
        }
    }

    [Fact]
    public async Task Tras_cinco_claves_actuales_incorrectas_la_cuenta_se_bloquea()
    {
        var servicio = Preparar(out var contexto, out var claves, out var usuario);
        using (contexto)
        {
            for (var i = 0; i < 5; i++)
            {
                await servicio.CambiarClaveAsync(usuario.IdUsuario, "Clave_Mala9", "Clave_Nueva26");
            }

            var errores = await servicio.CambiarClaveAsync(usuario.IdUsuario, "Clave_Valida1", "Clave_Nueva26");

            Assert.NotNull(usuario.BloqueadoHasta);
            Assert.Contains(errores, e => e.Contains("bloqueada"));
            Assert.True(claves.Verificar(usuario, "Clave_Valida1"));
        }
    }
}