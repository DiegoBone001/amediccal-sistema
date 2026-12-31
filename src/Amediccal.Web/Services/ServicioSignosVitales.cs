using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Services;

public sealed class ServicioSignosVitales : IServicioSignosVitales
{
    private readonly AmediccalDbContext _contexto;

    public ServicioSignosVitales(AmediccalDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<ResultadoRegistrarSignos> RegistrarAsync(DatosSignosVitales d, int idUsuario)
    {
        var errores = new List<string>();
        var avisos = new List<string>();

        var atencion = await _contexto.Atenciones.AsNoTracking()
            .FirstOrDefaultAsync(a => a.IdAtencion == d.IdAtencion);

        if (atencion is null)
        {
            errores.Add("La atención no existe.");
        }
        else if (atencion.EgresoEn is not null)
        {
            errores.Add("La atención ya está cerrada.");
        }

        var hayDatos = d.PresionSistolica is not null || d.PresionDiastolica is not null
            || d.FrecuenciaCardiaca is not null || d.FrecuenciaRespiratoria is not null
            || d.TemperaturaC is not null || d.SaturacionO2 is not null
            || d.PesoKg is not null || d.TallaCm is not null
            || d.GlucosaMgdl is not null || d.EscalaGlasgow is not null;

        if (!hayDatos)
        {
            errores.Add("Registre al menos un signo vital.");
        }

        if ((d.PresionSistolica is null) != (d.PresionDiastolica is null))
        {
            errores.Add("Escriba la presión sistólica y la diastólica juntas.");
        }
        else if (d.PresionSistolica is not null && d.PresionDiastolica >= d.PresionSistolica)
        {
            errores.Add("La presión diastólica debe ser menor que la sistólica.");
        }

        // Límites: (imposible si queda fuera) y (poco común, pide confirmar).
        // Son guardas contra errores de tipeo, no alertas clínicas.
        Revisar("La presión sistólica", d.PresionSistolica, 40, 300, 70, 200, "mmHg", errores, avisos);
        Revisar("La presión diastólica", d.PresionDiastolica, 20, 200, 40, 120, "mmHg", errores, avisos);
        Revisar("La frecuencia cardíaca", d.FrecuenciaCardiaca, 20, 250, 40, 160, "lpm", errores, avisos);
        Revisar("La frecuencia respiratoria", d.FrecuenciaRespiratoria, 4, 80, 8, 35, "rpm", errores, avisos);
        Revisar("La temperatura", d.TemperaturaC, 25, 45, 34, 40.5m, "°C", errores, avisos);
        Revisar("La saturación de oxígeno", d.SaturacionO2, 0, 100, 80, 100, "%", errores, avisos);
        Revisar("El peso", d.PesoKg, 0.3m, 400, 2, 250, "kg", errores, avisos);
        Revisar("La talla", d.TallaCm, 20, 250, 40, 210, "cm", errores, avisos);
        Revisar("La glucosa", d.GlucosaMgdl, 10, 1500, 40, 500, "mg/dL", errores, avisos);
        Revisar("La escala de Glasgow", d.EscalaGlasgow, 3, 15, 3, 15, "puntos", errores, avisos);

        if (errores.Count > 0)
        {
            return new ResultadoRegistrarSignos(errores, Array.Empty<string>(), null);
        }

        if (avisos.Count > 0 && !d.ConfirmaValoresInusuales)
        {
            return new ResultadoRegistrarSignos(Array.Empty<string>(), avisos, null);
        }

        var toma = new ConstantesVitales
        {
            IdAtencion = d.IdAtencion,
            TomadoPor = idUsuario,
            TomadoEn = DateTime.Now,
            PresionSistolica = (short?)d.PresionSistolica,
            PresionDiastolica = (short?)d.PresionDiastolica,
            FrecuenciaCardiaca = (short?)d.FrecuenciaCardiaca,
            FrecuenciaRespiratoria = (short?)d.FrecuenciaRespiratoria,
            TemperaturaC = Redondear(d.TemperaturaC, 1),
            SaturacionO2 = (byte?)d.SaturacionO2,
            PesoKg = Redondear(d.PesoKg, 2),
            TallaCm = Redondear(d.TallaCm, 1),
            GlucosaMgdl = (short?)d.GlucosaMgdl,
            EscalaGlasgow = (byte?)d.EscalaGlasgow
        };

        _contexto.SignosVitales.Add(toma);
        await _contexto.SaveChangesAsync();

        return new ResultadoRegistrarSignos(
            Array.Empty<string>(), Array.Empty<string>(), toma.IdConstantes);
    }

    public async Task<IReadOnlyList<ConstantesVitales>> ListarAsync(long idAtencion) =>
        await _contexto.SignosVitales.AsNoTracking()
            .Where(c => c.IdAtencion == idAtencion)
            .OrderByDescending(c => c.TomadoEn)
            .ToListAsync();

    private static decimal? Redondear(decimal? valor, int decimales) =>
        valor is null ? null : Math.Round(valor.Value, decimales);

    private static void Revisar(
        string nombre, decimal? valor, decimal minimo, decimal maximo,
        decimal avisoMinimo, decimal avisoMaximo, string unidad,
        List<string> errores, List<string> avisos)
    {
        if (valor is null)
        {
            return;
        }

        var v = valor.Value;
        if (v < minimo || v > maximo)
        {
            errores.Add($"{nombre} debe estar entre {minimo:0.##} y {maximo:0.##} {unidad}.");
        }
        else if (v < avisoMinimo || v > avisoMaximo)
        {
            avisos.Add($"{nombre} de {v:0.##} {unidad} es poco común.");
        }
    }
}
