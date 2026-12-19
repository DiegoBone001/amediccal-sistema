using System.Security.Claims;
using Amediccal.Web.Filters;
using Amediccal.Web.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;

namespace Amediccal.Web.Tests;

public class ExigirCambioClaveFilterTests
{
    private static ActionExecutingContext Crear(string controlador, bool autenticado, bool debeCambiar)
    {
        var claims = new List<Claim> { new(ClaimTypes.Name, "doctora") };
        if (debeCambiar)
        {
            claims.Add(new Claim(TiposDeClaim.DebeCambiarClave, "true"));
        }

        var identidad = autenticado ? new ClaimsIdentity(claims, "prueba") : new ClaimsIdentity();
        var http = new DefaultHttpContext { User = new ClaimsPrincipal(identidad) };

        var rutas = new RouteData();
        rutas.Values["controller"] = controlador;

        var contextoAccion = new ActionContext(http, rutas, new ActionDescriptor());
        return new ActionExecutingContext(
            contextoAccion,
            new List<IFilterMetadata>(),
            new Dictionary<string, object?>(),
            new object());
    }

    [Fact]
    public void Si_debe_cambiar_la_clave_y_va_a_otra_pagina_se_redirige()
    {
        var contexto = Crear("Home", autenticado: true, debeCambiar: true);

        new ExigirCambioClaveFilter().OnActionExecuting(contexto);

        var redireccion = Assert.IsType<RedirectToActionResult>(contexto.Result);
        Assert.Equal("CambioClave", redireccion.ControllerName);
    }

    [Fact]
    public void Si_ya_esta_en_la_pantalla_de_cambio_no_se_redirige()
    {
        var contexto = Crear("CambioClave", autenticado: true, debeCambiar: true);

        new ExigirCambioClaveFilter().OnActionExecuting(contexto);

        Assert.Null(contexto.Result);
    }

    [Fact]
    public void Puede_cerrar_sesion_aunque_deba_cambiar_la_clave()
    {
        var contexto = Crear("Cuenta", autenticado: true, debeCambiar: true);

        new ExigirCambioClaveFilter().OnActionExecuting(contexto);

        Assert.Null(contexto.Result);
    }

    [Fact]
    public void Si_no_debe_cambiar_la_clave_no_se_redirige()
    {
        var contexto = Crear("Home", autenticado: true, debeCambiar: false);

        new ExigirCambioClaveFilter().OnActionExecuting(contexto);

        Assert.Null(contexto.Result);
    }

    [Fact]
    public void Un_visitante_sin_sesion_no_se_redirige()
    {
        var contexto = Crear("Home", autenticado: false, debeCambiar: false);

        new ExigirCambioClaveFilter().OnActionExecuting(contexto);

        Assert.Null(contexto.Result);
    }
}
