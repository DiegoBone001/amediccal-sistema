using System.Security.Claims;
using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Amediccal.Web.Controllers;

[AllowAnonymous]
public class CuentaController : Controller
{
    private const string MensajeSinBase =
        "No se puede iniciar sesión: la base de datos no está configurada. Avise al administrador del sistema.";

    private readonly IServicioAutenticacion? _autenticacion;
    private readonly IServicioBitacora? _bitacora;
    private readonly ILogger<CuentaController> _logger;

    // La autenticación y la bitácora son opcionales: si la base no está
    // configurada no se registran, y el login muestra un aviso en lugar de un error 500.
    public CuentaController(
        ILogger<CuentaController> logger,
        IServicioAutenticacion? autenticacion = null,
        IServicioBitacora? bitacora = null)
    {
        _autenticacion = autenticacion;
        _bitacora = bitacora;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        if (_autenticacion is null)
        {
            ModelState.AddModelError(string.Empty, MensajeSinBase);
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel modelo)
    {
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        if (_autenticacion is null)
        {
            _logger.LogWarning("Inicio de sesión imposible: la base de datos no está configurada.");
            modelo.Clave = string.Empty;
            ModelState.AddModelError(string.Empty, MensajeSinBase);
            return View(modelo);
        }

        var usuario = await _autenticacion.ValidarCredencialesAsync(modelo.NombreUsuario, modelo.Clave);
        if (usuario is null)
        {
            _logger.LogWarning("Intento de inicio de sesión fallido.");

            // El texto escrito solo se usa para buscar la cuenta; no se guarda.
            if (_bitacora is not null)
            {
                await _bitacora.RegistrarAsync(
                    AccionesBitacora.LoginFallido,
                    "Usuario",
                    null,
                    "Intento de ingreso fallido.",
                    modelo.NombreUsuario?.Trim());
            }

            modelo.Clave = string.Empty;
            ModelState.AddModelError(string.Empty, "Usuario o clave incorrectos, o la cuenta está bloqueada temporalmente.");
            return View(modelo);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.IdUsuario.ToString()),
            new(ClaimTypes.Name, usuario.NombreUsuario),
            new(ClaimTypes.Role, usuario.Rol?.Nombre ?? string.Empty),
            new(TiposDeClaim.SelloSeguridad, ServicioSesion.CalcularSello(usuario))
        };

        if (usuario.DebeCambiarClave)
        {
            claims.Add(new Claim(TiposDeClaim.DebeCambiarClave, "true"));
        }

        var identidad = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identidad));

        if (_bitacora is not null)
        {
            await _bitacora.RegistrarAsync(
                AccionesBitacora.Login,
                "Usuario",
                usuario.IdUsuario,
                "Ingreso al sistema.",
                usuario.NombreUsuario);
        }

        if (usuario.DebeCambiarClave)
        {
            return RedirectToAction("Index", "CambioClave");
        }

        if (!string.IsNullOrEmpty(modelo.ReturnUrl) && Url.IsLocalUrl(modelo.ReturnUrl))
        {
            return LocalRedirect(modelo.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }
}