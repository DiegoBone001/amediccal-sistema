using Amediccal.Web.Models;
using Amediccal.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Data;

public static class AdministradorDesarrollo
{
    public const string NombreUsuario = "admin";
    public const string VariableClave = "ADMIN_DEV_PASSWORD";

    public static async Task CrearSiHaceFaltaAsync(
        IServiceProvider servicios,
        IConfiguration configuracion,
        ILogger logger)
    {
        var contexto = servicios.GetService<AmediccalDbContext>();
        if (contexto is null)
        {
            logger.LogWarning("No se creó el administrador de prueba: la base de datos no está configurada.");
            return;
        }

        var clave = configuracion[VariableClave];
        if (string.IsNullOrWhiteSpace(clave))
        {
            logger.LogWarning("No se creó el administrador de prueba: falta la variable {Variable}.", VariableClave);
            return;
        }

        try
        {
            if (await contexto.Usuarios.AnyAsync(u => u.NombreUsuario == NombreUsuario))
            {
                return;
            }

            var rol = await contexto.Roles.FirstOrDefaultAsync(r => r.Nombre == "ADMIN");
            if (rol is null)
            {
                logger.LogWarning("No se creó el administrador de prueba: no existe el rol ADMIN.");
                return;
            }

            var admin = new Usuario
            {
                NombreUsuario = NombreUsuario,
                Correo = "admin@amediccal.local",
                IdRol = rol.IdRol,
                DebeCambiarClave = true,
                Activo = true
            };
            admin.ClaveHash = servicios.GetRequiredService<IServicioClaves>().GenerarHash(admin, clave);

            contexto.Usuarios.Add(admin);
            await contexto.SaveChangesAsync();
            logger.LogInformation("Administrador de prueba creado: {Usuario}.", NombreUsuario);
        }
        catch (Exception ex)
        {
            logger.LogWarning("No se pudo crear el administrador de prueba: {Mensaje}", ex.Message);
        }
    }
}