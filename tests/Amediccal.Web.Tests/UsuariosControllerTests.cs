using Amediccal.Web.Controllers;
using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Amediccal.Web.Services;

namespace Amediccal.Web.Tests;

public class UsuariosControllerTests
{
    [Fact]
    public void El_listado_solo_permite_el_rol_admin()
    {
        var autorizacion = typeof(UsuariosController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .FirstOrDefault();

        Assert.NotNull(autorizacion);
        Assert.Equal(NombresRol.Admin, autorizacion!.Roles);
    }

    [Fact]
    public async Task El_listado_muestra_los_usuarios_ordenados_con_su_rol()
    {
        var opciones = new DbContextOptionsBuilder<AmediccalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var contexto = new AmediccalDbContext(opciones);

        contexto.Roles.Add(new Rol { IdRol = 4, Nombre = "DOCTOR" });
        contexto.Usuarios.Add(new Usuario { NombreUsuario = "zoila", Correo = "zoila@ejemplo.com", IdRol = 4, ClaveHash = "x" });
        contexto.Usuarios.Add(new Usuario { NombreUsuario = "ana", Correo = "ana@ejemplo.com", IdRol = 4, ClaveHash = "x" });
        await contexto.SaveChangesAsync();
        
        var controlador = new UsuariosController(contexto, new ServicioUsuarios(contexto, new ServicioClaves()));
        var resultado = await controlador.Index();

        var vista = Assert.IsType<ViewResult>(resultado);
        var filas = Assert.IsAssignableFrom<IEnumerable<UsuarioFilaViewModel>>(vista.Model).ToList();

        Assert.Equal(new[] { "ana", "zoila" }, filas.Select(f => f.NombreUsuario));
        Assert.All(filas, f => Assert.Equal("DOCTOR", f.Rol));
    }
}