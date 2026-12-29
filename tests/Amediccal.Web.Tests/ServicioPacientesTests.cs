using Amediccal.Web.Data;
using Amediccal.Web.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Amediccal.Web.Tests;

public class ServicioPacientesTests
{
    private static ServicioPacientes Preparar()
    {
        var opciones = new DbContextOptionsBuilder<AmediccalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ServicioPacientes(new AmediccalDbContext(opciones));
    }

    private static DatosPaciente Datos(
        string identificacion = "1710034065",
        DateOnly? nacimiento = null) =>
        new("CEDULA", identificacion, "Pérez", "Juan",
            nacimiento ?? new DateOnly(1990, 5, 20),
            "M", "O+", null, null, null, null);

    [Fact]
    public async Task Crea_un_paciente_valido()
    {
        var servicio = Preparar();

        var r = await servicio.CrearAsync(Datos());

        Assert.Empty(r.Errores);
        Assert.NotNull(r.IdPaciente);
    }

    [Fact]
    public async Task Rechaza_una_cedula_invalida()
    {
        var servicio = Preparar();

        var r = await servicio.CrearAsync(Datos("1710034066"));

        Assert.Contains("La cédula no es válida.", r.Errores);
    }

    [Fact]
    public async Task Rechaza_una_identificacion_repetida()
    {
        var servicio = Preparar();
        await servicio.CrearAsync(Datos());

        var r = await servicio.CrearAsync(Datos());

        Assert.Contains("Ya existe un paciente con esa identificación.", r.Errores);
    }

    [Fact]
    public async Task Rechaza_una_fecha_de_nacimiento_futura()
    {
        var servicio = Preparar();

        var r = await servicio.CrearAsync(Datos(nacimiento: DateOnly.FromDateTime(DateTime.Today.AddDays(1))));

        Assert.Contains("La fecha de nacimiento no puede ser futura.", r.Errores);
    }

    [Fact]
    public async Task Busca_por_apellido()
    {
        var servicio = Preparar();
        await servicio.CrearAsync(Datos());

        var encontrados = await servicio.BuscarAsync("Pérez");
        var vacios = await servicio.BuscarAsync("Gómez");

        Assert.Single(encontrados);
        Assert.Empty(vacios);
    }
}