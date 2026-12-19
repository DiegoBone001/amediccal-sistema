using Amediccal.Web.Controllers;
using Amediccal.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace Amediccal.Web.Tests;

public class PermisosPorRolTests
{
    private static T? Atributo<T>(Type tipo) where T : Attribute =>
        tipo.GetCustomAttributes(typeof(T), inherit: true).Cast<T>().FirstOrDefault();

    private static bool MetodoPermiteVisitantes(string nombre) =>
        typeof(HomeController).GetMethod(nombre)!
            .GetCustomAttributes(typeof(AllowAnonymousAttribute), inherit: true).Any();

    [Fact]
    public void La_administracion_solo_permite_el_rol_admin()
    {
        var autorizacion = Atributo<AuthorizeAttribute>(typeof(AdministracionController));

        Assert.NotNull(autorizacion);
        Assert.Equal(NombresRol.Admin, autorizacion!.Roles);
    }

    [Fact]
    public void El_cambio_de_clave_exige_sesion_iniciada()
    {
        Assert.NotNull(Atributo<AuthorizeAttribute>(typeof(CambioClaveController)));
    }

    [Fact]
    public void La_cuenta_permite_el_acceso_a_visitantes()
    {
        Assert.NotNull(Atributo<AllowAnonymousAttribute>(typeof(CuentaController)));
    }

    [Fact]
    public void Las_paginas_de_error_permiten_el_acceso_a_visitantes()
    {
        Assert.True(MetodoPermiteVisitantes(nameof(HomeController.Error)));
        Assert.True(MetodoPermiteVisitantes(nameof(HomeController.HttpStatus)));
    }
        [Fact]
    public void El_acceso_denegado_responde_403_con_la_pagina_de_estado()
    {
        var controlador = new HomeController(NullLogger<HomeController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        var resultado = controlador.AccesoDenegado();

        var vista = Assert.IsType<ViewResult>(resultado);
        Assert.Equal("HttpStatus", vista.ViewName);
        Assert.Equal(403, vista.Model);
        Assert.Equal(403, controlador.Response.StatusCode);
    }
}