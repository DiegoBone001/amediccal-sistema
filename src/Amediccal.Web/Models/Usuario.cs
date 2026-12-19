using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Amediccal.Web.Models;

[Table("Usuario", Schema = "seg")]
public class Usuario
{
    [Key]
    [Column("id_usuario")]
    public int IdUsuario { get; set; }

    [Column("nombre_usuario")]
    [MaxLength(60)]
    public string NombreUsuario { get; set; } = string.Empty;

    [Column("correo")]
    [MaxLength(120)]
    public string Correo { get; set; } = string.Empty;

    [Column("clave_hash")]
    [MaxLength(255)]
    public string ClaveHash { get; set; } = string.Empty;

    [Column("id_rol")]
    public byte IdRol { get; set; }

    [ForeignKey(nameof(IdRol))]
    public Rol? Rol { get; set; }

    [Column("debe_cambiar_clave")]
    public bool DebeCambiarClave { get; set; } = true;

    [Column("intentos_fallidos")]
    public byte IntentosFallidos { get; set; }

    [Column("bloqueado_hasta")]
    public DateTime? BloqueadoHasta { get; set; }

    [Column("ultimo_acceso")]
    public DateTime? UltimoAcceso { get; set; }

    [Column("activo")]
    public bool Activo { get; set; } = true;

    [Column("creado_en")]
    public DateTime CreadoEn { get; set; }
}