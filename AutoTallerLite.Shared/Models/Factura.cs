using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutoTallerLite.Models
{
    [Table("Facturas")]
    public class Factura
    {
        public const string EstadoEmitida = "Emitida";
        public const string EstadoAnulada = "Anulada";

        [Key]
        public int FacturaId { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int OrdenId { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int ClienteId { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int CAIId { get; set; }

        [Required]
        [StringLength(30)]
        [Display(Name = "Número de factura")]
        public string NumeroFactura { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Fecha de emisión")]
        public DateTime FechaEmision { get; set; } = DateTime.Now;

        [StringLength(20, ErrorMessage = "El RTN no puede superar los 20 caracteres.")]
        [Display(Name = "RTN del cliente")]
        public string? RTNCliente { get; set; }

        [Required(ErrorMessage = "Ingresa el nombre del cliente.")]
        [StringLength(160, ErrorMessage = "El nombre no puede superar los 160 caracteres.")]
        [Display(Name = "Nombre o razón social")]
        public string NombreCliente { get; set; } = string.Empty;

        [StringLength(250, ErrorMessage = "La dirección no puede superar los 250 caracteres.")]
        [Display(Name = "Dirección fiscal")]
        public string? DireccionCliente { get; set; }

        [Required]
        public decimal Subtotal { get; set; }

        [Required]
        public decimal DescuentoTotal { get; set; }

        [Required]
        public decimal ImpuestoTotal { get; set; }

        [Required]
        public decimal Total { get; set; }

        [Required]
        [StringLength(20)]
        public string Estado { get; set; } = EstadoEmitida;

        [ForeignKey(nameof(OrdenId))]
        public OrdenTrabajo OrdenTrabajo { get; set; } = null!;

        [ForeignKey(nameof(ClienteId))]
        public Cliente Cliente { get; set; } = null!;

        [ForeignKey(nameof(CAIId))]
        public CAI AutorizacionCAI { get; set; } = null!;

        public ICollection<DetalleFactura> Detalles { get; set; } = new List<DetalleFactura>();
    }
}
