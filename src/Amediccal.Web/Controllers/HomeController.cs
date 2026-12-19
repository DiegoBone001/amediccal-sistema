using System.Diagnostics;
using Amediccal.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Amediccal.Web.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    [Authorize]
    public IActionResult Index() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        var requestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        _logger.LogError("Error no controlado. Referencia: {RequestId}", requestId);
        return View(new ErrorViewModel { RequestId = requestId });
    }

    public IActionResult HttpStatus(int code)
    {
        _logger.LogWarning("Respuesta HTTP {Code} mostrada al usuario", code);
        return View(code);
    }

    [AllowAnonymous]
    public IActionResult AccesoDenegado()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View(nameof(HttpStatus), 403);
    }
}