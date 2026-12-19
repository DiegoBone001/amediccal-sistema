using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Amediccal.Web.Models;

public class CrearUsuarioViewModel
{
    [Required(ErrorMessage = "Escribe el nombre de usuario.")]
    [RegularExpression(@"^[a-zA-Z0-9._-]{3,60}$",
        ErrorMessage = "Usa de 3 a 60 caracteres: letras, números, punto, guion o guion bajo.")]
    [Display(Name = "Nombre de usuario")]
    public string NombreUsuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribe el correo.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    [MaxLength(120)]
    [Display(Name = "Correo")]
    public string Correo { get; set; } = string.Empty;

    [Range(1, 255, ErrorMessage = "Elige un rol.")]
    [Display(Name = "Rol")]
    public byte IdRol { get; set; }

    [Required(ErrorMessage = "Escribe la clave temporal.")]
    [DataType(DataType.Password)]
    [Display(Name = "Clave temporal")]
    public string ClaveTemporal { get; set; } = string.Empty;

    public IEnumerable<SelectListItem> Roles { get; set; } = Enumerable.Empty<SelectListItem>();
}