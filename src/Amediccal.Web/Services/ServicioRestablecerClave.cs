using System.Security.Cryptography;
using Amediccal.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Services;

public sealed class ServicioRestablecerClave : IServicioRestablecerClave
{
    private const string Mayusculas = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Minusculas = "abcdefghijkmnpqrstuvwxyz";
    private const string Digitos = "23456789";
    private const int Longitud = 12;

    private readonly AmediccalDbContext _contexto;
    private readonly IServicioClaves _claves;

    public ServicioRestablecerClave(AmediccalDbContext contexto, IServicioClaves claves)
    {
        _contexto = contexto;
        _claves = claves;
    }

    public async Task<ResultadoRestablecer> RestablecerAsync(int idUsuario, string? nombreUsuarioActual)
    {
        var usuario = await _contexto.Usuarios.FirstOrDefaultAsync(u => u.IdUsuario == idUsuario);
        if (usuario is null)
        {
            return Fallo("El usuario no existe.");
        }

        if (string.Equals(usuario.NombreUsuario, nombreUsuarioActual, StringComparison.OrdinalIgnoreCase))
        {
            return Fallo("Para cambiar tu propia clave usa la opción de cambio de clave.");
        }

        var clave = GenerarClaveTemporal();
        usuario.ClaveHash = _claves.GenerarHash(usuario, clave);
        usuario.DebeCambiarClave = true;
        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;
        await _contexto.SaveChangesAsync();

        return new ResultadoRestablecer(Array.Empty<string>(), usuario.NombreUsuario, clave);
    }

    private static ResultadoRestablecer Fallo(string error) =>
        new(new[] { error }, null, null);

    private static string GenerarClaveTemporal()
    {
        for (var intento = 0; intento < 10; intento++)
        {
            var clave = Construir();
            if (!ValidadorClaves.Validar(clave).Any())
            {
                return clave;
            }
        }

        throw new InvalidOperationException("No se pudo generar una clave temporal válida.");
    }

    private static string Construir()
    {
        const string todos = Mayusculas + Minusculas + Digitos;
        var caracteres = new List<char>
        {
            Elegir(Mayusculas), Elegir(Minusculas), Elegir(Digitos)
        };
        while (caracteres.Count < Longitud)
        {
            caracteres.Add(Elegir(todos));
        }

        for (var i = caracteres.Count - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (caracteres[i], caracteres[j]) = (caracteres[j], caracteres[i]);
        }

        return new string(caracteres.ToArray());
    }

    private static char Elegir(string origen) =>
        origen[RandomNumberGenerator.GetInt32(origen.Length)];
}