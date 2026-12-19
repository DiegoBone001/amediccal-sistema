using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Controllers;

[Authorize(Roles = NombresRol.Admin)]
public class UsuariosController : Controller
{
    private readonly AmediccalDbContext _contexto;

    public UsuariosController(AmediccalDbContext contexto)
    {
        _contexto = contexto;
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
}