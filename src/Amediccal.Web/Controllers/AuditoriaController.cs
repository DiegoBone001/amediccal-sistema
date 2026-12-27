using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Controllers;

[Authorize(Roles = NombresRol.Admin)]
public class AuditoriaController : Controller
{
    private const int PorPagina = 50;

    private readonly AmediccalDbContext _contexto;

    public AuditoriaController(AmediccalDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IActionResult> Index(int pagina = 1)
    {
        if (pagina < 1)
        {
            pagina = 1;
        }

        var consulta =
            from b in _contexto.Bitacoras.AsNoTracking()
            join a in _contexto.Usuarios.AsNoTracking()
                on b.IdUsuario equals (int?)a.IdUsuario into actores
            from a in actores.DefaultIfEmpty()
            join t in _contexto.Usuarios.AsNoTracking()
                on b.IdEntidad equals (long?)t.IdUsuario into afectados
            from t in afectados.DefaultIfEmpty()
            orderby b.IdBitacora descending
            select new AuditoriaFilaViewModel
            {
                IdBitacora = b.IdBitacora,
                FechaHora = b.FechaHora,
                Actor = a != null ? a.NombreUsuario : null,
                Accion = b.Accion,
                Entidad = b.Entidad,
                Afectado = b.Entidad == "Usuario" && t != null ? t.NombreUsuario : null,
                Detalle = b.Detalle,
                IpOrigen = b.IpOrigen
            };

        // Se piden PorPagina + 1 filas para saber si existe una página siguiente.
        var filas = await consulta
            .Skip((pagina - 1) * PorPagina)
            .Take(PorPagina + 1)
            .ToListAsync();

        var modelo = new AuditoriaViewModel
        {
            Pagina = pagina,
            HayMas = filas.Count > PorPagina,
            Filas = filas.Take(PorPagina).ToList()
        };

        return View(modelo);
    }
}