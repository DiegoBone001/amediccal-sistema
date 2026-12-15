using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Amediccal.Web.Models;

[Table("Rol", Schema = "seg")]
public class Rol
{
    [Key]
    [Column("id_rol")]
    public byte IdRol { get; set; }

    [Column("nombre")]
    [MaxLength(30)]
    public string Nombre { get; set; } = string.Empty;

    [Column("descripcion")]
    [MaxLength(200)]
    public string? Descripcion { get; set; }

    public ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();
}