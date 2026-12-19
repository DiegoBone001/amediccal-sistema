using Amediccal.Web.Services;

namespace Amediccal.Web.Tests;

public class ValidadorClavesTests
{
    [Fact]
    public void Una_clave_que_cumple_todo_no_tiene_errores()
    {
        Assert.Empty(ValidadorClaves.Validar("Clave_Nueva26", "Clave_Valida1"));
    }

    [Fact]
    public void Una_clave_vacia_se_rechaza()
    {
        Assert.NotEmpty(ValidadorClaves.Validar(""));
    }

    [Fact]
    public void Una_clave_corta_se_rechaza()
    {
        Assert.Contains(ValidadorClaves.Validar("Aa1_corta"), e => e.Contains("al menos"));
    }

    [Fact]
    public void Una_clave_sin_mayuscula_se_rechaza()
    {
        Assert.Contains(ValidadorClaves.Validar("clave_nueva26"), e => e.Contains("mayúscula"));
    }

    [Fact]
    public void Una_clave_sin_numero_se_rechaza()
    {
        Assert.Contains(ValidadorClaves.Validar("Clave_Nueva_x"), e => e.Contains("número"));
    }

    [Fact]
    public void La_clave_nueva_no_puede_ser_igual_a_la_actual()
    {
        Assert.Contains(ValidadorClaves.Validar("Clave_Valida1", "Clave_Valida1"), e => e.Contains("distinta"));
    }
}