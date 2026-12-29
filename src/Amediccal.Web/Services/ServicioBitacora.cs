using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Services;

public sealed class ServicioBitacora : IServicioBitacora
{
    private readonly AmediccalDbContext _contexto;
    private readonly IHttpContextAccessor _http;

    public ServicioBitacora(AmediccalDbContext contexto, IHttpContextAccessor http)
    {
        _contexto = contexto;
        _http = http;
    }

    public async Task RegistrarAsync(
        string accion,
        string entidad,
        long? idEntidad,
        string? detalle,
        string? nombreActor = null,
        int? idPaciente = null)
    {
        if (!AccionesBitacora.Permitidas.Contains(accion))
        {
            throw new ArgumentException($"Acción de bitácora no permitida: {accion}", nameof(accion));
        }

        var contextoHttp = _http.HttpContext;
        var actor = nombreActor ?? contextoHttp?.User.Identity?.Name;

        int? idUsuario = null;
        if (!string.IsNullOrWhiteSpace(actor))
        {
            idUsuario = await _contexto.Usuarios
                .Where(u => u.NombreUsuario == actor)
                .Select(u => (int?)u.IdUsuario)
                .FirstOrDefaultAsync();
        }

        _contexto.Bitacoras.Add(new Bitacora
        {
            IdUsuario = idUsuario,
            Accion = accion,
            Entidad = Recortar(entidad, 40)!,
            IdEntidad = idEntidad,
            IdPaciente = idPaciente,
            Detalle = Recortar(detalle, 500),
            IpOrigen = Recortar(contextoHttp?.Connection.RemoteIpAddress?.ToString(), 45),
            FechaHora = DateTime.Now
        });

        await _contexto.SaveChangesAsync();
    }

    private static string? Recortar(string? texto, int maximo) =>
        texto is null || texto.Length <= maximo ? texto : texto[..maximo];
}