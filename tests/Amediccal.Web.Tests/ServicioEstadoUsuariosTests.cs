using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Amediccal.Web.Tests;

public class ServicioEstadoUsuariosTests
{
    private static AmediccalDbContext CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<AmediccalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AmediccalDbContext(opciones);
    }

    private static Usuario NuevoUsuario(string nombre, bool activo = true) => new()
    {
        NombreUsuario = nombre,
        Correo = $"{nombre}@prueba.local",
        ClaveHash = "hash",
        IdRol = 1,
        Activo = activo
    };

    [Fact]
    public async Task Desactivar_UsuarioActivo_LoDejaInactivo()
    {
        using var contexto = CrearContexto();
        contexto.Usuarios.Add(NuevoUsuario("doctora1"));
        await contexto.SaveChangesAsync();
        var id = contexto.Usuarios.Single().IdUsuario;

        var errores = await new ServicioEstadoUsuarios(contexto).CambiarEstadoAsync(id, false, "admin");

        Assert.Empty(errores);
        Assert.False(contexto.Usuarios.Single().Activo);
    }

    [Fact]
    public async Task Activar_UsuarioInactivo_LoDejaActivo()
    {
        using var contexto = CrearContexto();
        contexto.Usuarios.Add(NuevoUsuario("doctora1", activo: false));
        await contexto.SaveChangesAsync();
        var id = contexto.Usuarios.Single().IdUsuario;

        var errores = await new ServicioEstadoUsuarios(contexto).CambiarEstadoAsync(id, true, "admin");

        Assert.Empty(errores);
        Assert.True(contexto.Usuarios.Single().Activo);
    }

    [Fact]
    public async Task Desactivar_LaPropiaCuenta_SeRechaza()
    {
        using var contexto = CrearContexto();
        contexto.Usuarios.Add(NuevoUsuario("admin"));
        await contexto.SaveChangesAsync();
        var id = contexto.Usuarios.Single().IdUsuario;

        var errores = await new ServicioEstadoUsuarios(contexto).CambiarEstadoAsync(id, false, "ADMIN");

        Assert.Single(errores);
        Assert.True(contexto.Usuarios.Single().Activo);
    }

    [Fact]
    public async Task CambiarEstado_UsuarioInexistente_DevuelveError()
    {
        using var contexto = CrearContexto();

        var errores = await new ServicioEstadoUsuarios(contexto).CambiarEstadoAsync(999, false, "admin");

        Assert.Single(errores);
    }

    [Fact]
    public async Task Desbloquear_QuitaBloqueoEIntentos()
    {
        using var contexto = CrearContexto();
        var usuario = NuevoUsuario("doctora1");
        usuario.IntentosFallidos = 5;
        usuario.BloqueadoHasta = DateTime.Now.AddMinutes(15);
        contexto.Usuarios.Add(usuario);
        await contexto.SaveChangesAsync();
        var id = contexto.Usuarios.Single().IdUsuario;

        var errores = await new ServicioEstadoUsuarios(contexto).DesbloquearAsync(id);

        Assert.Empty(errores);
        var guardado = contexto.Usuarios.Single();
        Assert.Equal(0, guardado.IntentosFallidos);
        Assert.Null(guardado.BloqueadoHasta);
    }

    [Fact]
    public async Task Desbloquear_UsuarioInexistente_DevuelveError()
    {
        using var contexto = CrearContexto();

        var errores = await new ServicioEstadoUsuarios(contexto).DesbloquearAsync(999);

        Assert.Single(errores);
    }
}