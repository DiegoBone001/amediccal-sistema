using System.ComponentModel.DataAnnotations;

namespace Amediccal.Web.Models;

public class LoginViewModel
{
    [Required(ErrorMessage = "Escribe tu usuario.")]
    [Display(Name = "Usuario")]
    public string NombreUsuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribe tu clave.")]
    [DataType(DataType.Password)]
    [Display(Name = "Clave")]
    public string Clave { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}