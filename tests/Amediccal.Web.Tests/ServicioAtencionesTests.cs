using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Tests;

public class ServicioAtencionesTests
{
    private static AmediccalDbContext CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<AmediccalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AmediccalDbContext(opciones);
    }

    private static int AgregarPaciente(AmediccalDbContext contexto, string identificacion)
    {
        var paciente = new Paciente
        {
            TipoIdentificacion = "CEDULA",
            Identificacion = identificacion,
            Apellidos = "Prueba",
            Nombres = "Paciente",
            FechaNacimiento = new DateOnly(1990, 1, 1),
            Sexo = "F",
            Activo = true
        };
        contexto.Pacientes.Add(paciente);
        contexto.SaveChanges();
        return paciente.IdPaciente;
    }

    private static DatosIngreso Datos(int idPaciente, string? motivo = "Dolor de cabeza", string? origen = "SIN_CITA")
        => new(idPaciente, origen, "AMBULATORIO", motivo, null, null, null, null);

    [Fact]
    public async Task Abre_atencion_y_crea_la_historia_con_numero_uno()
    {
        using var contexto = CrearContexto();
        var id = AgregarPaciente(contexto, "1710034065");
        var servicio = new ServicioAtenciones(contexto);

        var resultado = await servicio.AbrirAsync(Datos(id), 7);

        Assert.Empty(resultado.Errores);
        Assert.NotNull(resultado.IdAtencion);

        var historia = await contexto.HistoriasClinicas.SingleAsync();
        Assert.Equal(1, historia.NumeroHistoria);

        var atencion = await contexto.Atenciones.SingleAsync();
        Assert.Equal(7, atencion.RegistradoPor);
        Assert.Equal("Dolor de cabeza", atencion.MotivoConsulta);
        Assert.Null(atencion.EgresoEn);
    }

    [Fact]
    public async Task El_segundo_paciente_recibe_el_numero_dos()
    {
        using var contexto = CrearContexto();
        var a = AgregarPaciente(contexto, "1710034065");
        var b = AgregarPaciente(contexto, "0102030400");
        var servicio = new ServicioAtenciones(contexto);

        await servicio.AbrirAsync(Datos(a), 7);
        await servicio.AbrirAsync(Datos(b), 7);

        var numeros = await contexto.HistoriasClinicas
            .OrderBy(h => h.NumeroHistoria)
            .Select(h => h.NumeroHistoria)
            .ToListAsync();
        Assert.Equal(new[] { 1, 2 }, numeros);
    }

    [Fact]
    public async Task Sin_motivo_no_abre_la_atencion()
    {
        using var contexto = CrearContexto();
        var id = AgregarPaciente(contexto, "1710034065");
        var servicio = new ServicioAtenciones(contexto);

        var resultado = await servicio.AbrirAsync(Datos(id, motivo: "  "), 7);

        Assert.NotEmpty(resultado.Errores);
        Assert.Null(resultado.IdAtencion);
        Assert.Empty(contexto.Atenciones);
    }

    [Fact]
    public async Task Origen_invalido_no_abre_la_atencion()
    {
        using var contexto = CrearContexto();
        var id = AgregarPaciente(contexto, "1710034065");
        var servicio = new ServicioAtenciones(contexto);

        var resultado = await servicio.AbrirAsync(Datos(id, origen: "OTRO"), 7);

        Assert.NotEmpty(resultado.Errores);
        Assert.Empty(contexto.Atenciones);
    }

    [Fact]
    public async Task Paciente_inexistente_devuelve_error()
    {
        using var contexto = CrearContexto();
        var servicio = new ServicioAtenciones(contexto);

        var resultado = await servicio.AbrirAsync(Datos(999), 7);

        Assert.Contains("El paciente no existe.", resultado.Errores);
    }

    [Fact]
    public async Task No_permite_una_segunda_atencion_abierta_el_mismo_dia()
    {
        using var contexto = CrearContexto();
        var id = AgregarPaciente(contexto, "1710034065");
        var servicio = new ServicioAtenciones(contexto);

        await servicio.AbrirAsync(Datos(id), 7);
        var segunda = await servicio.AbrirAsync(Datos(id), 7);

        Assert.Contains("El paciente ya tiene una atención abierta hoy.", segunda.Errores);
        Assert.Single(contexto.Atenciones);
    }

    [Fact]
    public async Task Reutiliza_la_historia_cuando_la_atencion_anterior_ya_cerro()
    {
        using var contexto = CrearContexto();
        var id = AgregarPaciente(contexto, "1710034065");
        var servicio = new ServicioAtenciones(contexto);

        await servicio.AbrirAsync(Datos(id), 7);
        var primera = await contexto.Atenciones.SingleAsync();
        primera.EgresoEn = DateTime.Now;
        await contexto.SaveChangesAsync();

        var segunda = await servicio.AbrirAsync(Datos(id), 7);

        Assert.Empty(segunda.Errores);
        Assert.Single(contexto.HistoriasClinicas);
        Assert.Equal(2, contexto.Atenciones.Count());
    }
}