using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Amediccal.Web.Models;

[Table("ConstantesVitales", Schema = "hc")]
public class ConstantesVitales
{
    [Key]
    [Column("id_constantes")]
    public long IdConstantes { get; set; }

    [Column("id_atencion")]
    public long IdAtencion { get; set; }

    [Column("tomado_por")]
    public int TomadoPor { get; set; }

    [Column("tomado_en")]
    public DateTime TomadoEn { get; set; }

    [Column("presion_sistolica")]
    public short? PresionSistolica { get; set; }

    [Column("presion_diastolica")]
    public short? PresionDiastolica { get; set; }

    [Column("frecuencia_cardiaca")]
    public short? FrecuenciaCardiaca { get; set; }

    [Column("frecuencia_respiratoria")]
    public short? FrecuenciaRespiratoria { get; set; }

    [Column("temperatura_c")]
    public decimal? TemperaturaC { get; set; }

    [Column("saturacion_o2")]
    public byte? SaturacionO2 { get; set; }

    [Column("peso_kg")]
    public decimal? PesoKg { get; set; }

    [Column("talla_cm")]
    public decimal? TallaCm { get; set; }

    [Column("glucosa_mgdl")]
    public short? GlucosaMgdl { get; set; }

    [Column("escala_glasgow")]
    public byte? EscalaGlasgow { get; set; }
}