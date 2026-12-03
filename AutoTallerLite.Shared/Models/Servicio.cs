using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutoTallerLite.Models
{
    [Table("Servicios")]
    public class Servicio
    {
        [Key]
        public int ServicioId { get; set; }

        [Required(ErrorMessage = "Ingresa el nombre del servicio.")]
        [StringLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
        [Display(Name = "Nombre del servicio")]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(250, ErrorMessage = "La descripción no puede superar los 250 caracteres.")]
        [Display(Name = "Descripción")]
        public string? Descripcion { get; set; }

        [Required(ErrorMessage = "Ingresa el precio de referencia.")]
        [Range(0, 999999999.99, ErrorMessage = "Ingresa un precio válido mayor o igual a L 0.00.")]
        [Display(Name = "Precio de referencia (L)")]
        public decimal PrecioReferencia { get; set; }

        public ICollection<OrdenServicio> OrdenServicios { get; set; } = new List<OrdenServicio>();
    }
}
