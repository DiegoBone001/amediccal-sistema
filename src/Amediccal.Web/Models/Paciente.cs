using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Amediccal.Web.Models;

[Table("Paciente", Schema = "pac")]
public class Paciente
{
    [Key]
    [Column("id_paciente")]
    public int IdPaciente { get; set; }

    [Column("tipo_identificacion", TypeName = "varchar(10)")]
    public string TipoIdentificacion { get; set; } = string.Empty;

    [Column("identificacion")]
    [MaxLength(20)]
    public string Identificacion { get; set; } = string.Empty;

    [Column("apellidos")]
    [MaxLength(80)]
    public string Apellidos { get; set; } = string.Empty;

    [Column("nombres")]
    [MaxLength(80)]
    public string Nombres { get; set; } = string.Empty;

    [Column("fecha_nacimiento", TypeName = "date")]
    public DateOnly FechaNacimiento { get; set; }

    [Column("sexo", TypeName = "char(1)")]
    public string Sexo { get; set; } = string.Empty;

    [Column("tipo_sangre", TypeName = "varchar(3)")]
    public string? TipoSangre { get; set; }

    [Column("estado_civil", TypeName = "varchar(15)")]
    public string? EstadoCivil { get; set; }

    [Column("telefono", TypeName = "varchar(20)")]
    public string? Telefono { get; set; }

    [Column("correo")]
    [MaxLength(120)]
    public string? Correo { get; set; }

    [Column("direccion")]
    [MaxLength(200)]
    public string? Direccion { get; set; }

    [Column("activo")]
    public bool Activo { get; set; } = true;

    [Column("creado_en")]
    public DateTime CreadoEn { get; set; }
}