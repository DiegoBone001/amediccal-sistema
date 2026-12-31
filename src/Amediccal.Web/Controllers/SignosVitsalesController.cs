using System.Globalization;
using System.Security.Claims;
using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Amediccal.Web.Controllers;

[Authorize(Roles = $"{NombresRol.Admision},ENFERMERIA")]
public class SignosVitalesController : Controller
{
    private readonly IServicioAtenciones _atenciones;
    private readonly IServicioSignosVitales _signos;
    private readonly IServicioBitacora _bitacora;

    public SignosVitalesController(
        IServicioAtenciones atenciones,
        IServicioSignosVitales signos,
        IServicioBitacora bitacora)
    {
        _atenciones = atenciones;
        _signos = signos;
        _bitacora = bitacora;
    }

    [HttpGet]
    public async Task<IActionResult> Registrar(long idAtencion)
    {
        var atencion = await _atenciones.ObtenerAsync(idAtencion);
        if (atencion is null)
        {
            return NotFound();
        }

        return View(await ArmarModeloAsync(atencion, new SignosFormViewModel { IdAtencion = idAtencion }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Registrar(SignosFormViewModel modelo)
    {
        var atencion = await _atenciones.ObtenerAsync(modelo.IdAtencion);
        if (atencion is null)
        {
            return NotFound();
        }

        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var idUsuario))
        {
            return Forbid();
        }

        var errores = new List<string>();
        var temperatura = LeerDecimal(modelo.TemperaturaC, "La temperatura", errores);
        var peso = LeerDecimal(modelo.PesoKg, "El peso", errores);
        var talla = LeerDecimal(modelo.TallaCm, "La talla", errores);

        if (errores.Count == 0)
        {
            var resultado = await _signos.RegistrarAsync(
                new DatosSignosVitales(
                    modelo.IdAtencion,
                    modelo.PresionSistolica,
                    modelo.PresionDiastolica,
                    modelo.FrecuenciaCardiaca,
                    modelo.FrecuenciaRespiratoria,
                    temperatura,
                    modelo.SaturacionO2,
                    peso,
                    talla,
                    modelo.GlucosaMgdl,
                    modelo.EscalaGlasgow,
                    modelo.Confirmar),
                idUsuario);

            if (resultado.IdConstantes is not null)
            {
                // En la bitácora no van los valores, solo que se tomó la medición.
                await _bitacora.RegistrarAsync(
                    AccionesBitacora.Creacion, "ConstantesVitales", resultado.IdConstantes,
                    "Se registraron signos vitales.", null, atencion.IdPaciente);

                TempData["Mensaje"] = "Signos vitales registrados.";
                return RedirectToAction("Detalle", "Pacientes", new { id = atencion.IdPaciente });
            }

            errores.AddRange(resultado.Errores);
            modelo.Avisos = resultado.Avisos.ToList();

            if (modelo.Avisos.Count > 0)
            {
                // Que tenga que volver a confirmar, aunque ya hubiera marcado la casilla.
                ModelState.Remove(nameof(modelo.Confirmar));
                modelo.Confirmar = false;
            }
        }

        foreach (var error in errores)
        {
            ModelState.AddModelError(string.Empty, error);
        }

        return View(await ArmarModeloAsync(atencion, modelo));
    }

    private async Task<SignosFormViewModel> ArmarModeloAsync(
        ResumenAtencion atencion, SignosFormViewModel modelo)
    {
        modelo.IdPaciente = atencion.IdPaciente;
        modelo.NombrePaciente = atencion.NombrePaciente;
        modelo.Anteriores = await _signos.ListarAsync(atencion.IdAtencion);
        return modelo;
    }

    private static decimal? LeerDecimal(string? texto, string nombre, List<string> errores)
    {
        var limpio = (texto ?? string.Empty).Trim().Replace(',', '.');
        if (limpio.Length == 0)
        {
            return null;
        }

        if (decimal.TryParse(limpio, NumberStyles.Number, CultureInfo.InvariantCulture, out var valor))
        {
            return valor;
        }

        errores.Add($"{nombre} no es un número válido.");
        return null;
    }
}