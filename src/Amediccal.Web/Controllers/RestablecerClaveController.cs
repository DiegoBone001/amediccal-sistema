using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Amediccal.Web.Controllers;

[Authorize(Roles = NombresRol.Admin)]
public sealed class RestablecerClaveController : Controller
{
    private readonly IServicioRestablecerClave _servicio;
    private readonly IServicioBitacora _bitacora;

    public RestablecerClaveController(IServicioRestablecerClave servicio, IServicioBitacora bitacora)
    {
        _servicio = servicio;
        _bitacora = bitacora;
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

        await _bitacora.RegistrarAsync(
            AccionesBitacora.Modificacion,
            "Usuario",
            id,
            $"Se restableció la clave de {resultado.NombreUsuario}.");

        return View("ClaveRestablecida", resultado);
    }
}