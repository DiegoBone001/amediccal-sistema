using Amediccal.Web.Models;
using Microsoft.AspNetCore.Identity;

namespace Amediccal.Web.Services;

public sealed class ServicioClaves : IServicioClaves
{
    private readonly PasswordHasher<Usuario> _hasher = new();

    public string GenerarHash(Usuario usuario, string clave)
    {
        return _hasher.HashPassword(usuario, clave);
    }

    public bool Verificar(Usuario usuario, string clave)
    {
        if (string.IsNullOrWhiteSpace(clave) || string.IsNullOrWhiteSpace(usuario.ClaveHash))
        {
            return false;
        }

        var resultado = _hasher.VerifyHashedPassword(usuario, usuario.ClaveHash, clave);
        return resultado != PasswordVerificationResult.Failed;
    }
}