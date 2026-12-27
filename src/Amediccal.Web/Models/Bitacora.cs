using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Amediccal.Web.Models;

[Table("Bitacora", Schema = "seg")]
public class Bitacora
{
    [Key]
    [Column("id_bitacora")]
    public long IdBitacora { get; set; }

    [Column("id_usuario")]
    public int? IdUsuario { get; set; }

    [Column("accion")]
    [MaxLength(15)]
    public string Accion { get; set; } = string.Empty;

    [Column("entidad")]
    [MaxLength(40)]
    public string Entidad { get; set; } = string.Empty;

    [Column("id_entidad")]
    public long? IdEntidad { get; set; }

    [Column("id_paciente")]
    public int? IdPaciente { get; set; }

    [Column("detalle")]
    [MaxLength(500)]
    public string? Detalle { get; set; }

    [Column("ip_origen")]
    [MaxLength(45)]
    public string? IpOrigen { get; set; }

    [Column("fecha_hora")]
    public DateTime FechaHora { get; set; }
}