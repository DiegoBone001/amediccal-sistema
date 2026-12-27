using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace Amediccal.Web.Tests;

public class ServicioAutenticacionBitacoraTests
{
    private sealed class ClavesFalsas : IServicioClaves
    {
        public string GenerarHash(Usuario usuario, string clave) => "HASH:" + clave;
        public bool Verificar(Usuario usuario, string clave) => usuario.ClaveHash == "HASH:" + clave;
    }

    [Fact]
    public async Task Al_bloquearse_la_cuenta_queda_registro_en_bitacora()
    {
        var opciones = new DbContextOptionsBuilder<AmediccalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var contexto = new AmediccalDbContext(opciones);
        contexto.Roles.Add(new Rol { IdRol = 1, Nombre = "ADMIN" });
        contexto.Usuarios.Add(new Usuario
        {
            NombreUsuario = "lupita",
            Correo = "lupita@prueba.local",
            IdRol = 1,
            ClaveHash = "HASH:ClaveBuena123",
            Activo = true
        });
        await contexto.SaveChangesAsync();

        var servicio = new ServicioAutenticacion(
            contexto, new ClavesFalsas(), Options.Create(new OpcionesSeguridad()));

        for (var i = 0; i < 4; i++)
        {
            await servicio.ValidarCredencialesAsync("lupita", "mala");
        }
        Assert.Empty(contexto.Bitacoras);

        await servicio.ValidarCredencialesAsync("lupita", "mala");

        var fila = await contexto.Bitacoras.SingleAsync();
        Assert.Equal("LOGIN_FALLIDO", fila.Accion);
        Assert.Contains("bloqueada", fila.Detalle);
    }
}