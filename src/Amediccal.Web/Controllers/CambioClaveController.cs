using System.Security.Claims;
using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Amediccal.Web.Controllers;

[Authorize]
public class CambioClaveController : Controller
{
    private readonly IServicioCambioClave _servicio;
    private readonly IServicioSesion _sesion;
    private readonly ILogger<CambioClaveController> _logger;

    public CambioClaveController(
        IServicioCambioClave servicio,
        IServicioSesion sesion,
        ILogger<CambioClaveController> logger)
    {
        _servicio = servicio;
        _sesion = sesion;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View(new CambiarClaveViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CambiarClaveViewModel modelo)
    {
        if (!ModelState.IsValid)
        {
            return VistaLimpia(modelo);
        }

        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var idUsuario))
        {
            return RedirectToAction("Login", "Cuenta");
        }

        var errores = await _servicio.CambiarClaveAsync(idUsuario, modelo.ClaveActual, modelo.ClaveNueva);
        if (errores.Count > 0)
        {
            _logger.LogWarning("Cambio de clave rechazado.");
            foreach (var error in errores)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return VistaLimpia(modelo);
        }

        // Se emite la cookie de nuevo sin la marca de "debe cambiar la clave"
        // y con el sello de la clave nueva (las demás sesiones quedan cerradas).
        var sello = await _sesion.ObtenerSelloAsync(idUsuario);
        if (sello is null)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Cuenta");
        }

        var claims = User.Claims
            .Where(c => c.Type != TiposDeClaim.DebeCambiarClave && c.Type != TiposDeClaim.SelloSeguridad)
            .Append(new Claim(TiposDeClaim.SelloSeguridad, sello));
        var identidad = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identidad));

        _logger.LogInformation("Clave cambiada correctamente.");
        return RedirectToAction("Index", "Home");
    }

    private IActionResult VistaLimpia(CambiarClaveViewModel modelo)
    {
        modelo.ClaveActual = string.Empty;
        modelo.ClaveNueva = string.Empty;
        modelo.ConfirmarClave = string.Empty;
        return View(modelo);
    }
}