using System.ComponentModel.DataAnnotations;

namespace Amediccal.Web.Models;

public class CambiarClaveViewModel
{
    [Required(ErrorMessage = "Escribe tu clave actual.")]
    [DataType(DataType.Password)]
    [Display(Name = "Clave actual")]
    public string ClaveActual { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribe la clave nueva.")]
    [DataType(DataType.Password)]
    [Display(Name = "Clave nueva")]
    public string ClaveNueva { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma la clave nueva.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirmar clave nueva")]
    [Compare(nameof(ClaveNueva), ErrorMessage = "La confirmación no coincide con la clave nueva.")]
    public string ConfirmarClave { get; set; } = string.Empty;
}