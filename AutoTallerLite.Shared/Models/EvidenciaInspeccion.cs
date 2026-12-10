
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutoTallerLite.Models
{
    [Table("EvidenciasInspeccion")]
    public class EvidenciaInspeccion
    {
        public const string EtapaRecepcion = "Recepción";
        public const string EtapaDiagnostico = "Diagnóstico";
        public const string EtapaEnProceso = "En proceso";
        public const string EtapaEntrega = "Finalizado / Entrega";

        public static readonly IReadOnlyList<string> EtapasPermitidas =
        [
            EtapaRecepcion,
            EtapaDiagnostico,
            EtapaEnProceso,
            EtapaEntrega
        ];

        public const string ProveedorLocal = "Local";
        public const string ProveedorFileBrowser = "FileBrowser";
        public const string ProveedorReferencia = "Referencia";

        [Key]
        public int EvidenciaId { get; set; }

        public int? InspeccionId { get; set; }

        public int? OrdenId { get; set; }

        [Required]
        [StringLength(500)]
        public string RutaArchivo { get; set; } = string.Empty;

        [StringLength(250)]
        public string? Descripcion { get; set; }

        [Required]
        [StringLength(40)]
        public string Etapa { get; set; } = EtapaEnProceso;

        [StringLength(255)]
        public string? NombreOriginal { get; set; }

        [StringLength(100)]
        public string? TipoContenido { get; set; }

        [Required]
        [StringLength(30)]
        public string ProveedorAlmacenamiento { get; set; } = ProveedorLocal;

        public int? SubidoPorUsuarioId { get; set; }

        [Required]
        public DateTime FechaRegistro { get; set; } = DateTime.Now;

        [ForeignKey(nameof(InspeccionId))]
        public Inspeccion? Inspeccion { get; set; }

        [ForeignKey(nameof(OrdenId))]
        public OrdenTrabajo? OrdenTrabajo { get; set; }

        [ForeignKey(nameof(SubidoPorUsuarioId))]
        public Usuario? SubidoPorUsuario { get; set; }
    }
}
