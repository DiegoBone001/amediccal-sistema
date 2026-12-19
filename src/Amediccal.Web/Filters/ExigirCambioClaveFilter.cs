using Amediccal.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Amediccal.Web.Filters;

public sealed class ExigirCambioClaveFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        var usuario = context.HttpContext.User;
        if (usuario.Identity?.IsAuthenticated != true ||
            !usuario.HasClaim(TiposDeClaim.DebeCambiarClave, "true"))
        {
            return;
        }

        var controlador = context.RouteData.Values["controller"]?.ToString();
        if (string.Equals(controlador, "CambioClave", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(controlador, "Cuenta", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        context.Result = new RedirectToActionResult("Index", "CambioClave", null);
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
    }
}