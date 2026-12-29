using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Amediccal.Web.Models;

[Table("HistoriaClinica", Schema = "hc")]
public class HistoriaClinica
{
    [Key]
    [Column("id_historia")]
    public int IdHistoria { get; set; }

    [Column("id_paciente")]
    public int IdPaciente { get; set; }

    [Column("numero_historia")]
    public int NumeroHistoria { get; set; }

    [Column("fecha_apertura", TypeName = "date")]
    public DateOnly FechaApertura { get; set; }

    [Column("ultima_atencion", TypeName = "date")]
    public DateOnly? UltimaAtencion { get; set; }
}