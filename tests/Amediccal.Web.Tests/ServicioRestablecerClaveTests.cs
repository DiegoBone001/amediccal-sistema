using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Amediccal.Web.Tests;

public class ServicioRestablecerClaveTests
{
    private sealed class ClavesFalsas : IServicioClaves
    {
        public string GenerarHash(Usuario usuario, string clave) => "HASH:" + clave;
        public bool Verificar(Usuario usuario, string clave) => usuario.ClaveHash == "HASH:" + clave;
    }

    private static (AmediccalDbContext contexto, ServicioRestablecerClave servicio) Preparar()
    {
        var opciones = new DbContextOptionsBuilder<AmediccalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var contexto = new AmediccalDbContext(opciones);
        return (contexto, new ServicioRestablecerClave(contexto, new ClavesFalsas()));
    }

    private static async Task<Usuario> CrearUsuarioAsync(AmediccalDbContext contexto, string nombre)
    {
        var usuario = new Usuario
        {
            NombreUsuario = nombre,
            Correo = nombre + "@prueba.local",
            IdRol = 1,
            ClaveHash = "HASH:ClaveVieja123",
            DebeCambiarClave = false,
            IntentosFallidos = 5,
            BloqueadoHasta = DateTime.UtcNow.AddMinutes(10),
            Activo = true
        };
        contexto.Usuarios.Add(usuario);
        await contexto.SaveChangesAsync();
        return usuario;
    }

    [Fact]
    public async Task Usuario_inexistente_devuelve_error()
    {
        var (_, servicio) = Preparar();

        var r = await servicio.RestablecerAsync(999, "admin");

        Assert.Contains("El usuario no existe.", r.Errores);
        Assert.Null(r.ClaveTemporal);
    }

    [Fact]
    public async Task No_permite_restablecer_la_propia_cuenta()
    {
        var (contexto, servicio) = Preparar();
        var admin = await CrearUsuarioAsync(contexto, "admin");

        var r = await servicio.RestablecerAsync(admin.IdUsuario, "ADMIN");

        Assert.NotEmpty(r.Errores);
        Assert.Equal("HASH:ClaveVieja123", admin.ClaveHash);
    }

    [Fact]
    public async Task Restablecer_cambia_la_clave_obliga_a_cambiarla_y_quita_el_bloqueo()
    {
        var (contexto, servicio) = Preparar();
        var usuario = await CrearUsuarioAsync(contexto, "lupita");

        var r = await servicio.RestablecerAsync(usuario.IdUsuario, "admin");

        Assert.Empty(r.Errores);
        Assert.False(string.IsNullOrEmpty(r.ClaveTemporal));
        Assert.Equal("HASH:" + r.ClaveTemporal, usuario.ClaveHash);
        Assert.True(usuario.DebeCambiarClave);
        Assert.Equal(0, usuario.IntentosFallidos);
        Assert.Null(usuario.BloqueadoHasta);
    }

    [Fact]
    public async Task La_clave_temporal_cumple_las_reglas_de_clave()
    {
        var (contexto, servicio) = Preparar();
        var usuario = await CrearUsuarioAsync(contexto, "susana");

        var r = await servicio.RestablecerAsync(usuario.IdUsuario, "admin");

        Assert.Empty(ValidadorClaves.Validar(r.ClaveTemporal!));
    }

    [Fact]
    public async Task Dos_restablecimientos_generan_claves_distintas()
    {
        var (contexto, servicio) = Preparar();
        var usuario = await CrearUsuarioAsync(contexto, "pedro");

        var primera = await servicio.RestablecerAsync(usuario.IdUsuario, "admin");
        var segunda = await servicio.RestablecerAsync(usuario.IdUsuario, "admin");

        Assert.NotEqual(primera.ClaveTemporal, segunda.ClaveTemporal);
    }
}