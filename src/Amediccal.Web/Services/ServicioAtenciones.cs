using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Services;

public sealed class ServicioAtenciones : IServicioAtenciones
{
    // CITA queda para cuando exista la agenda.
    public static readonly string[] Origenes = { "SIN_CITA", "EMERGENCIA" };
    public static readonly string[] FormasLlegada = { "AMBULATORIO", "AMBULANCIA", "OTRO" };

    private readonly AmediccalDbContext _contexto;

    public ServicioAtenciones(AmediccalDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<ResultadoAbrirAtencion> AbrirAsync(DatosIngreso datos, int idUsuario)
    {
        var errores = new List<string>();

        var origen = (datos.Origen ?? string.Empty).Trim().ToUpperInvariant();
        var llegada = Normalizar(datos.FormaLlegada)?.ToUpperInvariant();
        var motivo = (datos.MotivoConsulta ?? string.Empty).Trim();
        var fuente = Normalizar(datos.FuenteInformacion);
        var entrega = Normalizar(datos.EntregaPaciente);
        var telefono = Normalizar(datos.TelefonoEntrega);
        var evento = Normalizar(datos.EventoExterno);

        if (!Origenes.Contains(origen))
        {
            errores.Add("Seleccione el origen de la atención.");
        }

        if (llegada is not null && !FormasLlegada.Contains(llegada))
        {
            errores.Add("La forma de llegada no es válida.");
        }

        if (motivo.Length == 0)
        {
            errores.Add("Escriba el motivo de la consulta.");
        }
        else if (motivo.Length > 1000)
        {
            errores.Add("El motivo de la consulta no puede superar 1000 caracteres.");
        }

        if (fuente?.Length > 120)
        {
            errores.Add("La fuente de información no puede superar 120 caracteres.");
        }

        if (entrega?.Length > 200)
        {
            errores.Add("El dato de quién entrega al paciente no puede superar 200 caracteres.");
        }

        if (telefono?.Length > 20)
        {
            errores.Add("El teléfono de quien entrega no puede superar 20 caracteres.");
        }

        if (evento?.Length > 1000)
        {
            errores.Add("El evento externo no puede superar 1000 caracteres.");
        }

        var paciente = await _contexto.Pacientes
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.IdPaciente == datos.IdPaciente);

        if (paciente is null)
        {
            errores.Add("El paciente no existe.");
        }
        else if (!paciente.Activo)
        {
            errores.Add("El paciente está inactivo.");
        }

        if (errores.Count > 0 || paciente is null)
        {
            return new ResultadoAbrirAtencion(errores, null);
        }

        var historia = await ObtenerOCrearHistoriaAsync(paciente.IdPaciente);

        var hoy = DateTime.Now.Date;
        var yaAbierta = await _contexto.Atenciones.AnyAsync(a =>
            a.IdHistoria == historia.IdHistoria && a.EgresoEn == null && a.IngresoEn >= hoy);

        if (yaAbierta)
        {
            return new ResultadoAbrirAtencion(
                new[] { "El paciente ya tiene una atención abierta hoy." }, null);
        }

        var ahora = DateTime.Now;
        var atencion = new Atencion
        {
            IdHistoria = historia.IdHistoria,
            Origen = origen,
            IngresoEn = ahora,
            FormaLlegada = llegada,
            FuenteInformacion = fuente,
            EntregaPaciente = entrega,
            TelefonoEntrega = telefono,
            MotivoConsulta = motivo,
            EventoExterno = evento,
            RegistradoPor = idUsuario
        };

        _contexto.Atenciones.Add(atencion);
        
        await _contexto.SaveChangesAsync();

        return new ResultadoAbrirAtencion(Array.Empty<string>(), atencion.IdAtencion);
    }

    private async Task<HistoriaClinica> ObtenerOCrearHistoriaAsync(int idPaciente)
    {
        var historia = await _contexto.HistoriasClinicas
            .FirstOrDefaultAsync(h => h.IdPaciente == idPaciente);

        if (historia is not null)
        {
            return historia;
        }

        var ultimo = await _contexto.HistoriasClinicas
            .MaxAsync(h => (int?)h.NumeroHistoria) ?? 0;

        historia = new HistoriaClinica
        {
            IdPaciente = idPaciente,
            NumeroHistoria = ultimo + 1,
            FechaApertura = DateOnly.FromDateTime(DateTime.Now)
        };

        _contexto.HistoriasClinicas.Add(historia);
        await _contexto.SaveChangesAsync();
        return historia;
    }

    private static string? Normalizar(string? texto)
    {
        var limpio = (texto ?? string.Empty).Trim();
        return limpio.Length == 0 ? null : limpio;
    }
}