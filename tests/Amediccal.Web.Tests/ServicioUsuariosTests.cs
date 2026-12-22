using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Tests;

public class ServicioUsuariosTests
{
    private static ServicioUsuarios Preparar(out AmediccalDbContext contexto, out ServicioClaves claves)
    {
        var opciones = new DbContextOptionsBuilder<AmediccalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        contexto = new AmediccalDbContext(opciones);
        claves = new ServicioClaves();

        contexto.Roles.Add(new Rol { IdRol = 4, Nombre = "DOCTOR" });
        contexto.Usuarios.Add(new Usuario
        {
            NombreUsuario = "doctora",
            Correo = "doctora@ejemplo.com",
            IdRol = 4,
            ClaveHash = "x"
        });
        contexto.SaveChanges();

        return new ServicioUsuarios(contexto, claves);
    }

    [Fact]
    public async Task Crear_un_usuario_valido_lo_guarda_con_cambio_de_clave_obligatorio()
    {
        var servicio = Preparar(out var contexto, out var claves);
        using (contexto)
        {
            var errores = await servicio.CrearAsync("enfermera1", "enfermera1@ejemplo.com", 4, "Clave_Temp2026");

            Assert.Empty(errores);
            var usuario = await contexto.Usuarios.SingleAsync(u => u.NombreUsuario == "enfermera1");
            Assert.True(usuario.DebeCambiarClave);
            Assert.True(usuario.Activo);
            Assert.True(claves.Verificar(usuario, "Clave_Temp2026"));
        }
    }

    [Fact]
    public async Task No_se_puede_repetir_el_nombre_de_usuario()
    {
        var servicio = Preparar(out var contexto, out _);
        using (contexto)
        {
            var errores = await servicio.CrearAsync("doctora", "otra@ejemplo.com", 4, "Clave_Temp2026");

            Assert.Contains(errores, e => e.Contains("nombre"));
            Assert.Equal(1, await contexto.Usuarios.CountAsync());
        }
    }

    [Fact]
    public async Task Una_clave_temporal_debil_se_rechaza_y_no_se_crea_el_usuario()
    {
        var servicio = Preparar(out var contexto, out _);
        using (contexto)
        {
            var errores = await servicio.CrearAsync("enfermera1", "enfermera1@ejemplo.com", 4, "corta");

            Assert.NotEmpty(errores);
            Assert.Equal(1, await contexto.Usuarios.CountAsync());
        }
    }

    [Fact]
    public async Task Un_rol_que_no_existe_se_rechaza()
    {
        var servicio = Preparar(out var contexto, out _);
        using (contexto)
        {
            var errores = await servicio.CrearAsync("enfermera1", "enfermera1@ejemplo.com", 99, "Clave_Temp2026");

            Assert.Contains(errores, e => e.Contains("rol"));
            Assert.Equal(1, await contexto.Usuarios.CountAsync());
        }
    }
}
