using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Tests;


public class ServicioSignosVitalesTests
{
    private static AmediccalDbContext CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<AmediccalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AmediccalDbContext(opciones);
    }

    private static long CrearAtencion(AmediccalDbContext contexto, bool cerrada = false)
    {
        var paciente = new Paciente
        {
            TipoIdentificacion = "CEDULA",
            Identificacion = "1710034065",
            Apellidos = "Prueba",
            Nombres = "Paciente",
            FechaNacimiento = new DateOnly(1990, 1, 1),
            Sexo = "F",
            Activo = true
        };
        contexto.Pacientes.Add(paciente);
        contexto.SaveChanges();

        var historia = new HistoriaClinica
        {
            IdPaciente = paciente.IdPaciente,
            NumeroHistoria = 1,
            FechaApertura = DateOnly.FromDateTime(DateTime.Now)
        };
        contexto.HistoriasClinicas.Add(historia);
        contexto.SaveChanges();

        var atencion = new Atencion
        {
            IdHistoria = historia.IdHistoria,
            Origen = "SIN_CITA",
            IngresoEn = DateTime.Now,
            MotivoConsulta = "Control",
            RegistradoPor = 1,
            EgresoEn = cerrada ? DateTime.Now : null
        };
        contexto.Atenciones.Add(atencion);
        contexto.SaveChanges();
        return atencion.IdAtencion;
    }

    private static DatosSignosVitales Datos(
        long id, int? sistolica = 120, int? diastolica = 80,
        decimal? temperatura = 36.5m, bool confirma = false) =>
        new(id, sistolica, diastolica, 70, 16, temperatura, 98, 70m, 170m, 95, 15, confirma);

    [Fact]
    public async Task Registra_los_signos_con_quien_y_cuando()
    {
        using var contexto = CrearContexto();
        var id = CrearAtencion(contexto);
        var servicio = new ServicioSignosVitales(contexto);

        var resultado = await servicio.RegistrarAsync(Datos(id), 5);

        Assert.Empty(resultado.Errores);
        Assert.NotNull(resultado.IdConstantes);
        var toma = await contexto.SignosVitales.SingleAsync();
        Assert.Equal(5, toma.TomadoPor);
        Assert.Equal((short)120, toma.PresionSistolica);
        Assert.Equal(36.5m, toma.TemperaturaC);
    }

    [Fact]
    public async Task Sin_ningun_valor_no_guarda()
    {
        using var contexto = CrearContexto();
        var id = CrearAtencion(contexto);
        var servicio = new ServicioSignosVitales(contexto);

        var vacio = new DatosSignosVitales(id, null, null, null, null, null, null, null, null, null, null, false);
        var resultado = await servicio.RegistrarAsync(vacio, 5);

        Assert.Contains("Registre al menos un signo vital.", resultado.Errores);
        Assert.Empty(contexto.SignosVitales);
    }

    [Fact]
    public async Task La_presion_debe_venir_completa()
    {
        using var contexto = CrearContexto();
        var id = CrearAtencion(contexto);
        var servicio = new ServicioSignosVitales(contexto);

        var resultado = await servicio.RegistrarAsync(Datos(id, diastolica: null), 5);

        Assert.NotEmpty(resultado.Errores);
        Assert.Empty(contexto.SignosVitales);
    }

    [Fact]
    public async Task La_diastolica_no_puede_ser_mayor_o_igual_a_la_sistolica()
    {
        using var contexto = CrearContexto();
        var id = CrearAtencion(contexto);
        var servicio = new ServicioSignosVitales(contexto);

        var resultado = await servicio.RegistrarAsync(Datos(id, sistolica: 80, diastolica: 120), 5);

        Assert.Contains("La presión diastólica debe ser menor que la sistólica.", resultado.Errores);
    }

    [Fact]
    public async Task Un_valor_imposible_se_rechaza()
    {
        using var contexto = CrearContexto();
        var id = CrearAtencion(contexto);
        var servicio = new ServicioSignosVitales(contexto);

        var resultado = await servicio.RegistrarAsync(Datos(id, temperatura: 60m), 5);

        Assert.NotEmpty(resultado.Errores);
        Assert.Empty(contexto.SignosVitales);
    }

    [Fact]
    public async Task Un_valor_poco_comun_pide_confirmacion_y_luego_se_guarda()
    {
        using var contexto = CrearContexto();
        var id = CrearAtencion(contexto);
        var servicio = new ServicioSignosVitales(contexto);

        var primero = await servicio.RegistrarAsync(Datos(id, temperatura: 41m), 5);
        Assert.Empty(primero.Errores);
        Assert.NotEmpty(primero.Avisos);
        Assert.Null(primero.IdConstantes);
        Assert.Empty(contexto.SignosVitales);

        var segundo = await servicio.RegistrarAsync(Datos(id, temperatura: 41m, confirma: true), 5);
        Assert.NotNull(segundo.IdConstantes);
        Assert.Single(contexto.SignosVitales);
    }

    [Fact]
    public async Task No_permite_registrar_en_una_atencion_cerrada()
    {
        using var contexto = CrearContexto();
        var id = CrearAtencion(contexto, cerrada: true);
        var servicio = new ServicioSignosVitales(contexto);

        var resultado = await servicio.RegistrarAsync(Datos(id), 5);

        Assert.Contains("La atención ya está cerrada.", resultado.Errores);
        Assert.Empty(contexto.SignosVitales);
    }
}