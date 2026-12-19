using Amediccal.Web.Models;

namespace Amediccal.Web.Services;

public interface IServicioClaves
{
    string GenerarHash(Usuario usuario, string clave);
    bool Verificar(Usuario usuario, string clave);
}