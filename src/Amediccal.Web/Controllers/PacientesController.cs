using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Amediccal.Web.Controllers;

// Si en NombresRol existen constantes para ENFERMERIA, DOCTOR y COBROS, úsalas aquí.
[Authorize(Roles = $"{NombresRol.Admision},ENFERMERIA,DOCTOR,COBROS")]
public class PacientesController : Controller
{
    private readonly IServicioPacientes _pacientes;
    private readonly IServicioBitacora _bitacora;
    private readonly IServicioAtenciones _atenciones;

    public PacientesController(
        IServicioPacientes pacientes,
        IServicioBitacora bitacora,
        IServicioAtenciones atenciones)
    {
        _pacientes = pacientes;
        _bitacora = bitacora;
        _atenciones = atenciones;
    }

    public async Task<IActionResult> Index(string? q)
    {
        ViewData["Busqueda"] = q;
        return View(await _pacientes.BuscarAsync(q));
    }

    public async Task<IActionResult> Detalle(int id)
    {
        var paciente = await _pacientes.ObtenerAsync(id);
        if (paciente is null)
        {
            return NotFound();
        }

        ViewData["AtencionAbierta"] = await _atenciones.ObtenerAbiertaHoyAsync(id);

        // Cada vez que alguien abre una ficha queda constancia, sin datos del paciente.
        await _bitacora.RegistrarAsync(
            AccionesBitacora.Consulta, "Paciente", id, "Se consultó la ficha del paciente.", null, id);

        return View(paciente);
    }

    [HttpGet]
    [Authorize(Roles = NombresRol.Admision)]
    public async Task<IActionResult> ExisteIdentificacion(string? tipo, string? identificacion) =>
        Json(new { idPaciente = await _pacientes.ObtenerIdPorIdentificacionAsync(tipo, identificacion) });

    public IActionResult Crear() => View(new PacienteFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = NombresRol.Admision)]
    public async Task<IActionResult> Crear(PacienteFormViewModel modelo)
    {
        var datos = new DatosPaciente(
            modelo.TipoIdentificacion,
            modelo.Identificacion,
            modelo.Apellidos,
            modelo.Nombres,
            modelo.FechaNacimiento is null ? null : DateOnly.FromDateTime(modelo.FechaNacimiento.Value),
            modelo.Sexo,
            modelo.TipoSangre,
            modelo.EstadoCivil,
            modelo.Telefono,
            modelo.Correo,
            modelo.Direccion);

        var resultado = await _pacientes.CrearAsync(datos);

        if (resultado.Errores.Count == 0)
        {
            await _bitacora.RegistrarAsync(
                AccionesBitacora.Creacion, "Paciente", resultado.IdPaciente,
                "Se registró un paciente.", null, resultado.IdPaciente);

            TempData["Mensaje"] = "Paciente registrado.";
            return RedirectToAction(nameof(Index));
        }

        foreach (var error in resultado.Errores)
        {
            ModelState.AddModelError(string.Empty, error);
        }

        return View(modelo);
    }
}