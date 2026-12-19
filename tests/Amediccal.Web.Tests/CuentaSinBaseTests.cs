using Amediccal.Web.Controllers;
using Amediccal.Web.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace Amediccal.Web.Tests;

public class CuentaSinBaseTests
{
    private static CuentaController CrearSinBase() =>
        new(NullLogger<CuentaController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

    [Fact]
    public void Sin_base_la_pantalla_de_login_muestra_un_aviso()
    {
        var controlador = CrearSinBase();

        var resultado = controlador.Login(returnUrl: null);

        Assert.IsType<ViewResult>(resultado);
        Assert.Contains(controlador.ModelState[string.Empty]!.Errors, e => e.ErrorMessage.Contains("base de datos"));
    }

    [Fact]
    public async Task Sin_base_el_intento_de_login_devuelve_la_vista_con_el_aviso()
    {
        var controlador = CrearSinBase();

        var resultado = await controlador.Login(new LoginViewModel { NombreUsuario = "admin", Clave = "Clave_Valida1" });

        var vista = Assert.IsType<ViewResult>(resultado);
        Assert.Equal(string.Empty, ((LoginViewModel)vista.Model!).Clave);
        Assert.Contains(controlador.ModelState[string.Empty]!.Errors, e => e.ErrorMessage.Contains("base de datos"));
    }
}
