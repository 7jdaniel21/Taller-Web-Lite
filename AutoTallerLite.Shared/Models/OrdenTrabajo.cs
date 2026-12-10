using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutoTallerLite.Models
{
    [Table("OrdenesTrabajo")]
    public class OrdenTrabajo
    {
        public const string EstadoPendiente = "Pendiente";
        public const string EstadoEnProceso = "En proceso";
        public const string EstadoFinalizada = "Finalizada";

        public static readonly IReadOnlyList<string> EstadosPermitidos =
        [
            EstadoPendiente,
            EstadoEnProceso,
            EstadoFinalizada
        ];

        [Key]
        public int OrdenId { get; set; }

        [Required(ErrorMessage = "Selecciona un vehículo.")]
        [Range(1, int.MaxValue, ErrorMessage = "Selecciona un vehículo válido.")]
        [Display(Name = "Vehículo")]
        public int VehiculoId { get; set; }

        [Required(ErrorMessage = "Selecciona un mecánico responsable.")]
        [Range(1, int.MaxValue, ErrorMessage = "Selecciona un mecánico válido.")]
        [Display(Name = "Mecánico asignado")]
        public int MecanicoId { get; set; }

        [Required]
        public DateTime Fecha { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "Ingresa el resumen del servicio o diagnóstico.")]
        [StringLength(250, ErrorMessage = "El resumen no puede superar los 250 caracteres.")]
        [Display(Name = "Servicio / diagnóstico resumido")]
        public string Servicio { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresa el costo estimado.")]
        [Range(0, 999999999.99, ErrorMessage = "Ingresa un costo válido mayor o igual a L 0.00.")]
        [Display(Name = "Costo estimado (L)")]
        public decimal Costo { get; set; }

        [Required(ErrorMessage = "Selecciona el estado de la orden.")]
        [StringLength(20)]
        [Display(Name = "Estado")]
        public string Estado { get; set; } = EstadoPendiente;

        [ForeignKey(nameof(VehiculoId))]
        public Vehiculo Vehiculo { get; set; } = null!;

        [ForeignKey(nameof(MecanicoId))]
        public Mecanico Mecanico { get; set; } = null!;

        public ICollection<OrdenServicio> OrdenServicios { get; set; } = new List<OrdenServicio>();

        public ICollection<Factura> Facturas { get; set; } = new List<Factura>();

        public ICollection<HistorialEstado> HistorialEstados { get; set; } = new List<HistorialEstado>();

        public ICollection<Inspeccion> Inspecciones { get; set; } = new List<Inspeccion>();

        public ICollection<ObservacionOrden> ObservacionesOrden { get; set; } = new List<ObservacionOrden>();

        public ICollection<EvidenciaInspeccion> Evidencias { get; set; } = new List<EvidenciaInspeccion>();
    }
}