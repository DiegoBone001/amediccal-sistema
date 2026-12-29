using System.Security.Claims;
using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Amediccal.Web.Controllers;

[Authorize(Roles = NombresRol.Admision)]
public class AtencionesController : Controller
{
    private readonly IServicioPacientes _pacientes;
    private readonly IServicioAtenciones _atenciones;
    private readonly IServicioBitacora _bitacora;

    public AtencionesController(
        IServicioPacientes pacientes,
        IServicioAtenciones atenciones,
        IServicioBitacora bitacora)
    {
        _pacientes = pacientes;
        _atenciones = atenciones;
        _bitacora = bitacora;
    }

    [HttpGet]
    public async Task<IActionResult> Abrir(int idPaciente)
    {
        var paciente = await _pacientes.ObtenerAsync(idPaciente);
        if (paciente is null)
        {
            return NotFound();
        }

        return View(new IngresoFormViewModel
        {
            IdPaciente = paciente.IdPaciente,
            NombrePaciente = $"{paciente.Apellidos} {paciente.Nombres}"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Abrir(IngresoFormViewModel modelo)
    {
        var paciente = await _pacientes.ObtenerAsync(modelo.IdPaciente);
        if (paciente is null)
        {
            return NotFound();
        }

        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var idUsuario))
        {
            return Forbid();
        }

        var datos = new DatosIngreso(
            modelo.IdPaciente,
            modelo.Origen,
            modelo.FormaLlegada,
            modelo.MotivoConsulta,
            modelo.FuenteInformacion,
            modelo.EntregaPaciente,
            modelo.TelefonoEntrega,
            modelo.EventoExterno);

        var resultado = await _atenciones.AbrirAsync(datos, idUsuario);

        if (resultado.Errores.Count == 0)
        {
            // En la bitácora va solo el número del paciente, nunca su nombre ni el motivo.
            await _bitacora.RegistrarAsync(
                AccionesBitacora.Creacion, "Atencion", resultado.IdAtencion,
                "Se abrió una atención.", null, modelo.IdPaciente);

            TempData["Mensaje"] = "Atención abierta.";
            return RedirectToAction("Detalle", "Pacientes", new { id = modelo.IdPaciente });
        }

        foreach (var error in resultado.Errores)
        {
            ModelState.AddModelError(string.Empty, error);
        }

        modelo.NombrePaciente = $"{paciente.Apellidos} {paciente.Nombres}";
        return View(modelo);
    }
}