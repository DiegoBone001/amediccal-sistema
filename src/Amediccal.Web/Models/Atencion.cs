using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Amediccal.Web.Models;

[Table("Atencion", Schema = "hc")]
public class Atencion
{
    [Key]
    [Column("id_atencion")]
    public long IdAtencion { get; set; }

    [Column("id_historia")]
    public int IdHistoria { get; set; }

    [Column("id_cita")]
    public long? IdCita { get; set; }

    [Column("id_doctor")]
    public int? IdDoctor { get; set; }

    [Column("origen")]
    [MaxLength(10)]
    public string Origen { get; set; } = string.Empty;

    [Column("ingreso_en")]
    public DateTime IngresoEn { get; set; }

    [Column("forma_llegada")]
    [MaxLength(11)]
    public string? FormaLlegada { get; set; }

    [Column("fuente_informacion")]
    [MaxLength(120)]
    public string? FuenteInformacion { get; set; }

    [Column("entrega_paciente")]
    [MaxLength(200)]
    public string? EntregaPaciente { get; set; }

    [Column("telefono_entrega")]
    [MaxLength(20)]
    public string? TelefonoEntrega { get; set; }

    [Column("motivo_consulta")]
    [MaxLength(1000)]
    public string MotivoConsulta { get; set; } = string.Empty;

    [Column("evento_externo")]
    [MaxLength(1000)]
    public string? EventoExterno { get; set; }

    // Los siguientes campos los llena el doctor (módulo 3).
    [Column("antecedentes")]
    public string? Antecedentes { get; set; }

    [Column("enfermedad_actual")]
    public string? EnfermedadActual { get; set; }

    [Column("examen_fisico")]
    public string? ExamenFisico { get; set; }

    [Column("examenes_solicitados")]
    public string? ExamenesSolicitados { get; set; }

    [Column("plan_tratamiento")]
    public string? PlanTratamiento { get; set; }

    [Column("condicion_egreso")]
    [MaxLength(15)]
    public string? CondicionEgreso { get; set; }

    [Column("egreso_en")]
    public DateTime? EgresoEn { get; set; }

    [Column("registrado_por")]
    public int RegistradoPor { get; set; }
}
