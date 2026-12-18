using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Amediccal.Web.Tests;

public class ServicioAutenticacionTests
{
    private static ServicioAutenticacion Preparar(out AmediccalDbContext contexto)
    {
        var opciones = new DbContextOptionsBuilder<AmediccalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        contexto = new AmediccalDbContext(opciones);
        var claves = new ServicioClaves();

        contexto.Roles.Add(new Rol { IdRol = 4, Nombre = "DOCTOR" });

        var activo = new Usuario { NombreUsuario = "doctora", Correo = "doctora@ejemplo.com", IdRol = 4, Activo = true };
        activo.ClaveHash = claves.GenerarHash(activo, "Clave_Valida1");

        var inactivo = new Usuario { NombreUsuario = "inactivo", Correo = "inactivo@ejemplo.com", IdRol = 4, Activo = false };
        inactivo.ClaveHash = claves.GenerarHash(inactivo, "Clave_Valida1");

        contexto.Usuarios.AddRange(activo, inactivo);
        contexto.SaveChanges();

        return new ServicioAutenticacion(contexto, claves, Options.Create(new OpcionesSeguridad()));
    }

    [Fact]
    public async Task Con_credenciales_correctas_devuelve_el_usuario_y_su_rol()
    {
        var servicio = Preparar(out var contexto);
        using (contexto)
        {
            var usuario = await servicio.ValidarCredencialesAsync("doctora", "Clave_Valida1");

            Assert.NotNull(usuario);
            Assert.Equal("DOCTOR", usuario!.Rol!.Nombre);
            Assert.NotNull(usuario.UltimoAcceso);
        }
    }

    [Fact]
    public async Task Con_clave_incorrecta_no_entra()
    {
        var servicio = Preparar(out var contexto);
        using (contexto)
        {
            Assert.Null(await servicio.ValidarCredencialesAsync("doctora", "Clave_Mala9"));
        }
    }

    [Fact]
    public async Task Con_usuario_inexistente_no_entra()
    {
        var servicio = Preparar(out var contexto);
        using (contexto)
        {
            Assert.Null(await servicio.ValidarCredencialesAsync("nadie", "Clave_Valida1"));
        }
    }

    [Fact]
    public async Task Un_usuario_inactivo_no_entra_aunque_la_clave_sea_correcta()
    {
        var servicio = Preparar(out var contexto);
        using (contexto)
        {
            Assert.Null(await servicio.ValidarCredencialesAsync("inactivo", "Clave_Valida1"));
        }
    }
}