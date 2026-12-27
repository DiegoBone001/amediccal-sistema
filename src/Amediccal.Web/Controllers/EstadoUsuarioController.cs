using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Amediccal.Web.Controllers;

[Authorize(Roles = NombresRol.Admin)]
public class EstadoUsuarioController : Controller
{
    private readonly IServicioEstadoUsuarios _estado;
    private readonly IServicioBitacora _bitacora;

    public EstadoUsuarioController(IServicioEstadoUsuarios estado, IServicioBitacora bitacora)
    {
        _estado = estado;
        _bitacora = bitacora;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cambiar(int id, bool activar)
    {
        var errores = await _estado.CambiarEstadoAsync(id, activar, User.Identity?.Name);

        if (errores.Count == 0)
        {
            await _bitacora.RegistrarAsync(
                AccionesBitacora.Modificacion,
                "Usuario",
                id,
                activar ? "Se activó la cuenta." : "Se desactivó la cuenta.");
        }

        TempData["Mensaje"] = errores.Count == 0
            ? (activar ? "Usuario activado." : "Usuario desactivado.")
            : string.Join(" ", errores);

        return RedirectToAction("Index", "Usuarios");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Desbloquear(int id)
    {
        var errores = await _estado.DesbloquearAsync(id);

        if (errores.Count == 0)
        {
            await _bitacora.RegistrarAsync(
                AccionesBitacora.Modificacion,
                "Usuario",
                id,
                "Se desbloqueó la cuenta.");
        }

        TempData["Mensaje"] = errores.Count == 0
            ? "Cuenta desbloqueada."
            : string.Join(" ", errores);

        return RedirectToAction("Index", "Usuarios");
    }
}