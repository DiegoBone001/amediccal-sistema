using Amediccal.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Amediccal.Web.Controllers;

[Authorize(Roles = NombresRol.Admin)]
public class AdministracionController : Controller
{
    public IActionResult Index() => View();
}