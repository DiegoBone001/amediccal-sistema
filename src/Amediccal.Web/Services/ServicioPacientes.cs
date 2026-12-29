using System.Net.Mail;
using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Services;

public sealed class ServicioPacientes : IServicioPacientes
{
    public static readonly string[] TiposIdentificacion = { "CEDULA", "PASAPORTE", "OTRO" };
    public static readonly string[] TiposSangre = { "A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-" };
    public static readonly string[] EstadosCiviles = { "Soltero", "Casado", "Divorciado", "Viudo", "Unión libre" };

    private const int MaximoResultados = 50;

    private readonly AmediccalDbContext _contexto;

    public ServicioPacientes(AmediccalDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<ResultadoCrearPaciente> CrearAsync(DatosPaciente datos)
    {
        var tipoId = (datos.TipoIdentificacion ?? string.Empty).Trim().ToUpperInvariant();
        var identificacion = (datos.Identificacion ?? string.Empty).Trim();
        var apellidos = (datos.Apellidos ?? string.Empty).Trim();
        var nombres = (datos.Nombres ?? string.Empty).Trim();
        var sexo = (datos.Sexo ?? string.Empty).Trim().ToUpperInvariant();
        var sangre = Limpiar(datos.TipoSangre)?.ToUpperInvariant();
        var estadoCivil = Limpiar(datos.EstadoCivil);
        var telefono = Limpiar(datos.Telefono);
        var correo = Limpiar(datos.Correo);
        var direccion = Limpiar(datos.Direccion);

        var errores = new List<string>();

        if (!TiposIdentificacion.Contains(tipoId))
        {
            errores.Add("El tipo de identificación no es válido.");
        }

        if (identificacion.Length == 0)
        {
            errores.Add("La identificación es obligatoria.");
        }
        else if (identificacion.Length > 20)
        {
            errores.Add("La identificación no puede pasar de 20 caracteres.");
        }
        else if (tipoId == "CEDULA" && !ValidadorCedula.EsValida(identificacion))
        {
            errores.Add("La cédula no es válida.");
        }

        if (apellidos.Length == 0) errores.Add("Los apellidos son obligatorios.");
        if (nombres.Length == 0) errores.Add("Los nombres son obligatorios.");
        if (apellidos.Length > 80 || nombres.Length > 80)
        {
            errores.Add("Los nombres y apellidos no pueden pasar de 80 caracteres.");
        }

        if (datos.FechaNacimiento is null)
        {
            errores.Add("La fecha de nacimiento es obligatoria.");
        }
        else
        {
            var hoy = DateOnly.FromDateTime(DateTime.Today);
            if (datos.FechaNacimiento > hoy)
            {
                errores.Add("La fecha de nacimiento no puede ser futura.");
            }
            else if (datos.FechaNacimiento < hoy.AddYears(-120))
            {
                errores.Add("La fecha de nacimiento no es razonable.");
            }
        }

        if (sexo != "M" && sexo != "F")
        {
            errores.Add("El sexo debe ser M o F.");
        }

        if (sangre is not null && !TiposSangre.Contains(sangre))
        {
            errores.Add("El tipo de sangre no es válido.");
        }

        if (estadoCivil is not null && estadoCivil.Length > 15)
        {
            errores.Add("El estado civil no puede pasar de 15 caracteres.");
        }

        if (telefono is not null && (telefono.Length > 20 || !telefono.All(c => char.IsAsciiDigit(c) || c is '+' or '-' or ' ')))
        {
            errores.Add("El teléfono solo puede tener números, espacios, + y -, hasta 20 caracteres.");
        }

        if (correo is not null && (correo.Length > 120 || !MailAddress.TryCreate(correo, out _)))
        {
            errores.Add("El correo no es válido.");
        }

        if (direccion is not null && direccion.Length > 200)
        {
            errores.Add("La dirección no puede pasar de 200 caracteres.");
        }

                // El duplicado se revisa junto con los demás errores, para no corregir de a uno.
        if (TiposIdentificacion.Contains(tipoId)
            && identificacion.Length > 0 && identificacion.Length <= 20
            && await _contexto.Pacientes.AnyAsync(p =>
                p.TipoIdentificacion == tipoId && p.Identificacion == identificacion))
        {
            errores.Add("Ya existe un paciente con esa identificación.");
        }

        if (errores.Count > 0)
        {
            return new ResultadoCrearPaciente(errores, null);
        }

        var paciente = new Paciente
        {
            TipoIdentificacion = tipoId,
            Identificacion = identificacion,
            Apellidos = apellidos,
            Nombres = nombres,
            FechaNacimiento = datos.FechaNacimiento!.Value,
            Sexo = sexo,
            TipoSangre = sangre,
            EstadoCivil = estadoCivil,
            Telefono = telefono,
            Correo = correo,
            Direccion = direccion,
            Activo = true,
            CreadoEn = DateTime.Now
        };

        _contexto.Pacientes.Add(paciente);
        await _contexto.SaveChangesAsync();

        return new ResultadoCrearPaciente(Array.Empty<string>(), paciente.IdPaciente);
    }

    public async Task<IReadOnlyList<Paciente>> BuscarAsync(string? texto)
    {
        var consulta = _contexto.Pacientes.AsNoTracking().AsQueryable();

        var terminos = (texto ?? string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var t in terminos)
        {
            var termino = t;
            consulta = consulta.Where(p =>
                p.Identificacion.Contains(termino) ||
                p.Apellidos.Contains(termino) ||
                p.Nombres.Contains(termino));
        }

        return await consulta
            .OrderBy(p => p.Apellidos)
            .ThenBy(p => p.Nombres)
            .Take(MaximoResultados)
            .ToListAsync();
    }

    public Task<Paciente?> ObtenerAsync(int idPaciente) =>
        _contexto.Pacientes.AsNoTracking().FirstOrDefaultAsync(p => p.IdPaciente == idPaciente);

    
    public Task<int?> ObtenerIdPorIdentificacionAsync(string? tipo, string? identificacion)
    {
        var t = (tipo ?? string.Empty).Trim().ToUpperInvariant();
        var i = (identificacion ?? string.Empty).Trim();
        return _contexto.Pacientes
            .AsNoTracking()
            .Where(p => p.TipoIdentificacion == t && p.Identificacion == i)
            .Select(p => (int?)p.IdPaciente)
            .FirstOrDefaultAsync();
    }

    private static string? Limpiar(string? valor)
    {
        var limpio = valor?.Trim();
        return string.IsNullOrEmpty(limpio) ? null : limpio;
    }
}