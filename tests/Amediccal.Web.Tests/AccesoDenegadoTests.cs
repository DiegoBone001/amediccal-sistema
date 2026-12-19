using Amediccal.Web.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace Amediccal.Web.Tests;

public class AccesoDenegadoTests
{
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
