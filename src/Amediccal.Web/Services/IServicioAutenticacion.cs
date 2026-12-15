using Amediccal.Web.Models;

namespace Amediccal.Web.Services;

public interface IServicioAutenticacion
{
    Task<Usuario?> ValidarCredencialesAsync(string nombreUsuario, string clave);
}