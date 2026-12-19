using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Controllers;

[Authorize(Roles = NombresRol.Admin)]
public class UsuariosController : Controller
{
    private readonly AmediccalDbContext _contexto;
    private readonly IServicioUsuarios _usuarios;

    public UsuariosController(AmediccalDbContext contexto, IServicioUsuarios usuarios)
    {
        _contexto = contexto;
        _usuarios = usuarios;
    }

    public async Task<IActionResult> Index()
    {
        var usuarios = await _contexto.Usuarios
            .AsNoTracking()
            .OrderBy(u => u.NombreUsuario)
            .Select(u => new UsuarioFilaViewModel
            {
                IdUsuario = u.IdUsuario,
                NombreUsuario = u.NombreUsuario,
                Correo = u.Correo,
                Rol = u.Rol!.Nombre,
                Activo = u.Activo,
                UltimoAcceso = u.UltimoAcceso,
                BloqueadoHasta = u.BloqueadoHasta
            })
            .ToListAsync();

        return View(usuarios);
    }

    [HttpGet]
    public async Task<IActionResult> Crear()
    {
        return View(await CargarRolesAsync(new CrearUsuarioViewModel()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(CrearUsuarioViewModel modelo)
    {
        if (ModelState.IsValid)
        {
            var errores = await _usuarios.CrearAsync(
                modelo.NombreUsuario, modelo.Correo, modelo.IdRol, modelo.ClaveTemporal);

            if (errores.Count == 0)
            {
                TempData["Mensaje"] =
                    $"Usuario {modelo.NombreUsuario.Trim()} creado. Deberá cambiar su clave al entrar por primera vez.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in errores)
            {
                ModelState.AddModelError(string.Empty, error);
            }
        }

        modelo.ClaveTemporal = string.Empty;
        return View(await CargarRolesAsync(modelo));
    }

    private async Task<CrearUsuarioViewModel> CargarRolesAsync(CrearUsuarioViewModel modelo)
    {
        modelo.Roles = await _contexto.Roles
            .AsNoTracking()
            .OrderBy(r => r.Nombre)
            .Select(r => new SelectListItem(r.Nombre, r.IdRol.ToString()))
            .ToListAsync();
        return modelo;
    }
}