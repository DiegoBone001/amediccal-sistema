using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Amediccal.Web.Tests;

public class AdministradorDesarrolloTests
{
    private static ServiceProvider CrearServicios()
    {
        var servicios = new ServiceCollection();
        servicios.AddDbContext<AmediccalDbContext>(
            opciones => opciones.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        servicios.AddSingleton<IServicioClaves, ServicioClaves>();
        return servicios.BuildServiceProvider();
    }

    private static IConfiguration Configuracion(string? clave)
    {
        var valores = new Dictionary<string, string?>();
        if (clave is not null)
        {
            valores[AdministradorDesarrollo.VariableClave] = clave;
        }
        return new ConfigurationBuilder().AddInMemoryCollection(valores).Build();
    }

    private static async Task<AmediccalDbContext> PrepararContextoAsync(IServiceScope ambito)
    {
        var contexto = ambito.ServiceProvider.GetRequiredService<AmediccalDbContext>();
        contexto.Roles.Add(new Rol { IdRol = 1, Nombre = "ADMIN" });
        await contexto.SaveChangesAsync();
        return contexto;
    }

    [Fact]
    public async Task Crea_el_administrador_guardando_solo_el_hash()
    {
        using var proveedor = CrearServicios();
        using var ambito = proveedor.CreateScope();
        var contexto = await PrepararContextoAsync(ambito);

        await AdministradorDesarrollo.CrearSiHaceFaltaAsync(
            ambito.ServiceProvider, Configuracion("Admin_Dev2026"), NullLogger.Instance);

        var admin = await contexto.Usuarios.SingleAsync();
        Assert.Equal("admin", admin.NombreUsuario);
        Assert.NotEqual("Admin_Dev2026", admin.ClaveHash);
        Assert.True(admin.DebeCambiarClave);
    }

    [Fact]
    public async Task No_crea_el_administrador_si_falta_la_clave()
    {
        using var proveedor = CrearServicios();
        using var ambito = proveedor.CreateScope();
        var contexto = await PrepararContextoAsync(ambito);

        await AdministradorDesarrollo.CrearSiHaceFaltaAsync(
            ambito.ServiceProvider, Configuracion(null), NullLogger.Instance);

        Assert.Empty(await contexto.Usuarios.ToListAsync());
    }

    [Fact]
    public async Task No_duplica_el_administrador_si_ya_existe()
    {
        using var proveedor = CrearServicios();
        using var ambito = proveedor.CreateScope();
        var contexto = await PrepararContextoAsync(ambito);
        var configuracion = Configuracion("Admin_Dev2026");

        await AdministradorDesarrollo.CrearSiHaceFaltaAsync(ambito.ServiceProvider, configuracion, NullLogger.Instance);
        await AdministradorDesarrollo.CrearSiHaceFaltaAsync(ambito.ServiceProvider, configuracion, NullLogger.Instance);

        Assert.Equal(1, await contexto.Usuarios.CountAsync());
    }
}