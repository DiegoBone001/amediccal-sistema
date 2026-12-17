namespace Amediccal.Web.Models;

public class OpcionesSeguridad
{
    public int MaxIntentosFallidos { get; set; } = 5;
    public int MinutosBloqueo { get; set; } = 15;
}