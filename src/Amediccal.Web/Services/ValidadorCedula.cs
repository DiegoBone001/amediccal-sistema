namespace Amediccal.Web.Services;

public static class ValidadorCedula
{
    public static bool EsValida(string? cedula)
    {
        if (cedula is null || cedula.Length != 10 || !cedula.All(char.IsAsciiDigit))
        {
            return false;
        }

        var provincia = int.Parse(cedula[..2]);
        if ((provincia < 1 || provincia > 24) && provincia != 30)
        {
            return false;
        }

        if (cedula[2] - '0' >= 6)
        {
            return false;
        }

        var suma = 0;
        for (var i = 0; i < 9; i++)
        {
            var digito = cedula[i] - '0';
            var producto = i % 2 == 0 ? digito * 2 : digito;
            if (producto > 9)
            {
                producto -= 9;
            }
            suma += producto;
        }

        var verificador = (10 - suma % 10) % 10;
        return verificador == cedula[9] - '0';
    }
}