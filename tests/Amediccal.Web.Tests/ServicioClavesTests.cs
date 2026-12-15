using Amediccal.Web.Models;
using Amediccal.Web.Services;

namespace Amediccal.Web.Tests;

public class ServicioClavesTests
{
    private readonly ServicioClaves _servicio = new();

    [Fact]
    public void El_hash_no_contiene_la_clave_en_texto()
    {
        var hash = _servicio.GenerarHash(new Usuario(), "MiClave_Segura1");

        Assert.DoesNotContain("MiClave_Segura1", hash);
    }

    [Fact]
    public void Acepta_la_clave_correcta_y_rechaza_la_incorrecta()
    {
        var usuario = new Usuario();
        usuario.ClaveHash = _servicio.GenerarHash(usuario, "MiClave_Segura1");

        Assert.True(_servicio.Verificar(usuario, "MiClave_Segura1"));
        Assert.False(_servicio.Verificar(usuario, "OtraClave_2"));
    }

    [Fact]
    public void Dos_hashes_de_la_misma_clave_son_distintos()
    {
        var usuario = new Usuario();

        var hash1 = _servicio.GenerarHash(usuario, "MiClave_Segura1");
        var hash2 = _servicio.GenerarHash(usuario, "MiClave_Segura1");

        Assert.NotEqual(hash1, hash2);
    }

    [Fact]
    public void Rechaza_si_la_clave_esta_vacia()
    {
        var usuario = new Usuario { ClaveHash = "cualquier-cosa" };

        Assert.False(_servicio.Verificar(usuario, ""));
    }
}
