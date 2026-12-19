namespace Amediccal.Web.Services;

public static class ValidadorClaves
{
    public const int LongitudMinima = 10;

    public static IReadOnlyList<string> Validar(string? claveNueva, string? claveActual = null)
    {
        var errores = new List<string>();

        if (string.IsNullOrEmpty(claveNueva))
        {
            errores.Add("La nueva clave es obligatoria.");
            return errores;
        }

        if (claveNueva.Length < LongitudMinima)
        {
            errores.Add($"La clave debe tener al menos {LongitudMinima} caracteres.");
        }

        if (!claveNueva.Any(char.IsUpper))
        {
            errores.Add("La clave debe incluir al menos una letra mayúscula.");
        }

        if (!claveNueva.Any(char.IsLower))
        {
            errores.Add("La clave debe incluir al menos una letra minúscula.");
        }

        if (!claveNueva.Any(char.IsDigit))
        {
            errores.Add("La clave debe incluir al menos un número.");
        }

        if (claveActual is not null && claveNueva == claveActual)
        {
            errores.Add("La nueva clave debe ser distinta de la actual.");
        }

        return errores;
    }
}