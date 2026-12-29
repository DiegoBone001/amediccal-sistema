using Amediccal.Web.Services;
using Xunit;

namespace Amediccal.Web.Tests;

public class ValidadorCedulaTests
{
    [Fact]
    public void Acepta_una_cedula_con_digito_verificador_correcto()
    {
        Assert.True(ValidadorCedula.EsValida("1710034065"));
    }

    [Theory]
    [InlineData("1710034066")]   // verificador equivocado
    [InlineData("9910034065")]   // provincia inexistente
    [InlineData("171003406")]    // muy corta
    [InlineData("17100340a5")]   // con letra
    public void Rechaza_cedulas_invalidas(string cedula)
    {
        Assert.False(ValidadorCedula.EsValida(cedula));
    }
}