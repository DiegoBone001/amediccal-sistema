using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Services;

/// <summary>
/// Cuenta los intentos fallidos de clave y bloquea la cuenta temporalmente.
/// Lo usan el inicio de sesión y el cambio de clave, para que ambos
/// respeten el mismo límite.
/// </summary>
public static class RegistroIntentosFallidos
{
    // intentos_fallidos es token de concurrencia: si otra petición cambió al
    // usuario entre la lectura y el guardado, se recarga y se vuelve a aplicar.
    private const int MaximoReintentos = 5;

    public static bool EstaBloqueado(Usuario usuario, DateTime ahora) =>
        usuario.BloqueadoHasta is not null && usuario.BloqueadoHasta > ahora;

    public static Task RegistrarFalloAsync(
        AmediccalDbContext contexto, Usuario usuario, OpcionesSeguridad opciones, DateTime ahora)
    {
        return GuardarAsync(contexto, usuario, u =>
        {
            // Si otra petición ya bloqueó la cuenta, no hay nada más que contar.
            if (EstaBloqueado(u, ahora))
            {
                return;
            }

            u.IntentosFallidos++;
            if (u.IntentosFallidos >= opciones.MaxIntentosFallidos)
            {
                u.BloqueadoHasta = ahora.AddMinutes(opciones.MinutosBloqueo);
                u.IntentosFallidos = 0;
            }
        });
    }

    /// <summary>
    /// Aplica los cambios y guarda. Si el usuario cambió en otra petición,
    /// recarga sus datos y aplica los cambios de nuevo.
    /// </summary>
    public static async Task GuardarAsync(
        AmediccalDbContext contexto, Usuario usuario, Action<Usuario> aplicarCambios)
    {
        for (var reintento = 0; ; reintento++)
        {
            aplicarCambios(usuario);
            try
            {
                await contexto.SaveChangesAsync();
                return;
            }
            catch (DbUpdateConcurrencyException) when (reintento < MaximoReintentos)
            {
                await contexto.Entry(usuario).ReloadAsync();
            }
        }
    }
}
