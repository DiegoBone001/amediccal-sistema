using System.Security.Claims;
using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Tests;

public class ServicioSesionTests
{
    private static ServicioSesion Preparar(out AmediccalDbContext contexto, out Usuario usuario)
    {
        var opciones = new DbContextOptionsBuilder<AmediccalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        contexto = new AmediccalDbContext(opciones);

        contexto.Roles.Add(new Rol { IdRol = 1, Nombre = "ADMIN" });
        contexto.Roles.Add(new Rol { IdRol = 4, Nombre = "DOCTOR" });
        usuario = new Usuario
        {
            NombreUsuario = "doctora",
            Correo = "doctora@ejemplo.com",
            ClaveHash = "hash-inicial",
            IdRol = 4,
            Activo = true
        };
        contexto.Usuarios.Add(usuario);
        contexto.SaveChanges();

        return new ServicioSesion(contexto);
    }

    private static ClaimsPrincipal Sesion(Usuario usuario, string? sello)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, usuario.IdUsuario.ToString()) };
        if (sello is not null)
        {
            claims.Add(new Claim(TiposDeClaim.SelloSeguridad, sello));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Prueba"));
    }

    [Fact]
    public async Task Una_sesion_recien_iniciada_es_valida()
    {
        var servicio = Preparar(out var contexto, out var usuario);
        using (contexto)
        {
            var sesion = Sesion(usuario, ServicioSesion.CalcularSello(usuario));

            Assert.True(await servicio.EsValidaAsync(sesion));
        }
    }

    [Fact]
    public async Task Al_desactivar_al_usuario_su_sesion_deja_de_ser_valida()
    {
        var servicio = Preparar(out var contexto, out var usuario);
        using (contexto)
        {
            var sesion = Sesion(usuario, ServicioSesion.CalcularSello(usuario));

            usuario.Activo = false;
            await contexto.SaveChangesAsync();

            Assert.False(await servicio.EsValidaAsync(sesion));
        }
    }

    [Fact]
    public async Task Al_cambiar_la_clave_las_sesiones_anteriores_dejan_de_ser_validas()
    {
        var servicio = Preparar(out var contexto, out var usuario);
        using (contexto)
        {
            var sesion = Sesion(usuario, ServicioSesion.CalcularSello(usuario));

            usuario.ClaveHash = "hash-nuevo";
            await contexto.SaveChangesAsync();

            Assert.False(await servicio.EsValidaAsync(sesion));
            Assert.True(await servicio.EsValidaAsync(Sesion(usuario, await servicio.ObtenerSelloAsync(usuario.IdUsuario))));
        }
    }

    [Fact]
    public async Task Al_cambiar_el_rol_la_sesion_deja_de_ser_valida()
    {
        var servicio = Preparar(out var contexto, out var usuario);
        using (contexto)
        {
            var sesion = Sesion(usuario, ServicioSesion.CalcularSello(usuario));

            usuario.IdRol = 1;
            await contexto.SaveChangesAsync();

            Assert.False(await servicio.EsValidaAsync(sesion));
        }
    }

    [Fact]
    public async Task Una_sesion_sin_sello_no_es_valida()
    {
        var servicio = Preparar(out var contexto, out var usuario);
        using (contexto)
        {
            Assert.False(await servicio.EsValidaAsync(Sesion(usuario, null)));
        }
    }
}
