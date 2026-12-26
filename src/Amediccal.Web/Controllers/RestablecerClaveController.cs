using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Amediccal.Web.Controllers;

[Authorize(Roles = NombresRol.Admin)]
public sealed class RestablecerClaveController : Controller
{
    private readonly IServicioRestablecerClave _servicio;

    public RestablecerClaveController(IServicioRestablecerClave servicio)
    {
        _servicio = servicio;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Restablecer(int id)
    {
        var resultado = await _servicio.RestablecerAsync(id, User.Identity?.Name);
        if (resultado.Errores.Count > 0)
        {
            TempData["Mensaje"] = string.Join(" ", resultado.Errores);
            return RedirectToAction("Index", "Usuarios");
        }

        return View("ClaveRestablecida", resultado);
    }
}