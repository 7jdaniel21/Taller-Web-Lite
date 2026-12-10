using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutoTallerLite.Models
{
    [Table("CAI")]
    public class CAI
    {
        public const string EstadoActivo = "Activo";
        public const string EstadoInactivo = "Inactivo";
        public const string EstadoAgotado = "Agotado";

        public static readonly IReadOnlyList<string> EstadosPermitidos =
        [
            EstadoActivo,
            EstadoInactivo,
            EstadoAgotado
        ];

        [Key]
        public int CAIId { get; set; }

        [Required(ErrorMessage = "Ingresa el código CAI.")]
        [StringLength(100, ErrorMessage = "El código CAI no puede superar los 100 caracteres.")]
        [Display(Name = "Código CAI")]
        public string CodigoCAI { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresa el tipo de documento.")]
        [StringLength(30, ErrorMessage = "El tipo de documento no puede superar los 30 caracteres.")]
        [Display(Name = "Tipo de documento")]
        public string TipoDocumento { get; set; } = "01";

        [Required(ErrorMessage = "Ingresa el establecimiento.")]
        [StringLength(10, ErrorMessage = "El establecimiento no puede superar los 10 caracteres.")]
        [Display(Name = "Establecimiento")]
        public string Establecimiento { get; set; } = "000";

        [Required(ErrorMessage = "Ingresa el punto de emisión.")]
        [StringLength(10, ErrorMessage = "El punto de emisión no puede superar los 10 caracteres.")]
        [Display(Name = "Punto de emisión")]
        public string PuntoEmision { get; set; } = "001";

        [Required(ErrorMessage = "Ingresa el rango inicial.")]
        [StringLength(20, ErrorMessage = "El rango inicial no puede superar los 20 caracteres.")]
        [Display(Name = "Rango inicial")]
        public string RangoInicial { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresa el rango final.")]
        [StringLength(20, ErrorMessage = "El rango final no puede superar los 20 caracteres.")]
        [Display(Name = "Rango final")]
        public string RangoFinal { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresa la fecha límite de emisión.")]
        [DataType(DataType.Date)]
        [Display(Name = "Fecha límite de emisión")]
        public DateTime FechaLimiteEmision { get; set; }

        [Required(ErrorMessage = "Ingresa el próximo correlativo disponible.")]
        [StringLength(20, ErrorMessage = "El correlativo no puede superar los 20 caracteres.")]
        [Display(Name = "Próximo correlativo")]
        public string CorrelativoActual { get; set; } = string.Empty;

        [Required(ErrorMessage = "Selecciona el estado.")]
        [StringLength(20)]
        [Display(Name = "Estado")]
        public string Estado { get; set; } = EstadoActivo;

        public ICollection<Factura> Facturas { get; set; } = new List<Factura>();
    }
}
