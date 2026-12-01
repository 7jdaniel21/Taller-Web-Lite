using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutoTallerLite.Models
{
    [Table("ObservacionesOrden")]
    public class ObservacionOrden
    {
        [Key]
        public int ObservacionId { get; set; }

        [Required(ErrorMessage = "Debe seleccionar una orden de trabajo.")]
        [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar una orden de trabajo válida.")]
        [Display(Name = "Orden de trabajo")]
        public int OrdenId { get; set; }

        [Required(ErrorMessage = "La fecha de registro es obligatoria.")]
        [Display(Name = "Fecha de registro")]
        public DateTime Fecha { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "Debe ingresar una observación.")]
        [StringLength(500, ErrorMessage = "La descripción no puede superar los 500 caracteres.")]
        [Display(Name = "Descripción de la observación")]
        public string Descripcion { get; set; } = string.Empty;

        [ForeignKey(nameof(OrdenId))]
        public OrdenTrabajo OrdenTrabajo { get; set; } = null!;
    }
}