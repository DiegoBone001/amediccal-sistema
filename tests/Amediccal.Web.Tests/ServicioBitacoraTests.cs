using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Amediccal.Web.Tests;

public class ServicioBitacoraTests
{
    private static (AmediccalDbContext contexto, ServicioBitacora servicio) Preparar()
    {
        var opciones = new DbContextOptionsBuilder<AmediccalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var contexto = new AmediccalDbContext(opciones);
        return (contexto, new ServicioBitacora(contexto, new HttpContextAccessor()));
    }

    private static async Task<Usuario> CrearUsuarioAsync(AmediccalDbContext contexto, string nombre)
    {
        var usuario = new Usuario
        {
            NombreUsuario = nombre,
            Correo = nombre + "@prueba.local",
            IdRol = 1,
            ClaveHash = "HASH",
            Activo = true
        };
        contexto.Usuarios.Add(usuario);
        await contexto.SaveChangesAsync();
        return usuario;
    }

    [Fact]
    public async Task Registra_la_accion_con_el_actor_indicado()
    {
        var (contexto, servicio) = Preparar();
        var admin = await CrearUsuarioAsync(contexto, "admin");

        await servicio.RegistrarAsync(
            AccionesBitacora.Creacion, "Usuario", 7, "Se creó el usuario doctora2.", "admin");

        var fila = await contexto.Bitacoras.SingleAsync();
        Assert.Equal(admin.IdUsuario, fila.IdUsuario);
        Assert.Equal("CREACION", fila.Accion);
        Assert.Equal("Usuario", fila.Entidad);
        Assert.Equal(7, fila.IdEntidad);
    }

    [Fact]
    public async Task Actor_desconocido_guarda_id_usuario_nulo()
    {
        var (contexto, servicio) = Preparar();

        await servicio.RegistrarAsync(
            AccionesBitacora.LoginFallido, "Usuario", null, "Clave incorrecta", "nadie");

        var fila = await contexto.Bitacoras.SingleAsync();
        Assert.Null(fila.IdUsuario);
    }

    [Fact]
    public async Task Recorta_el_detalle_a_500_caracteres()
    {
        var (contexto, servicio) = Preparar();

        await servicio.RegistrarAsync(
            AccionesBitacora.Modificacion, "Usuario", 1, new string('x', 900));

        var fila = await contexto.Bitacoras.SingleAsync();
        Assert.Equal(500, fila.Detalle!.Length);
    }

    [Fact]
    public async Task Rechaza_una_accion_que_la_tabla_no_permite()
    {
        var (_, servicio) = Preparar();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            servicio.RegistrarAsync("RESTABLECER", "Usuario", 1, null));
    }
}