using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Tests;

public class MapeoSeguridadTests
{
    private static AmediccalDbContext CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<AmediccalDbContext>()
            .UseSqlServer("Server=localhost;Database=AmediccalDB;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        return new AmediccalDbContext(opciones);
    }

    [Fact]
    public void Usuario_se_mapea_a_la_tabla_seg_Usuario()
    {
        using var contexto = CrearContexto();
        var entidad = contexto.Model.FindEntityType(typeof(Usuario))!;

        Assert.Equal("Usuario", entidad.GetTableName());
        Assert.Equal("seg", entidad.GetSchema());
        Assert.Equal("clave_hash", entidad.FindProperty(nameof(Usuario.ClaveHash))!.GetColumnName());
        Assert.Equal("intentos_fallidos", entidad.FindProperty(nameof(Usuario.IntentosFallidos))!.GetColumnName());
    }

    [Fact]
    public void Rol_se_mapea_a_la_tabla_seg_Rol()
    {
        using var contexto = CrearContexto();
        var entidad = contexto.Model.FindEntityType(typeof(Rol))!;

        Assert.Equal("Rol", entidad.GetTableName());
        Assert.Equal("seg", entidad.GetSchema());
        Assert.Equal("id_rol", entidad.FindProperty(nameof(Rol.IdRol))!.GetColumnName());
    }
}