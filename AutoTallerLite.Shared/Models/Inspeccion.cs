using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutoTallerLite.Models
{
    [Table("Inspecciones")]
    public class Inspeccion
    {
        [Key]
        public int InspeccionId { get; set; }

        [Required(ErrorMessage = "Debe seleccionar una orden de trabajo.")]
        [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar una orden de trabajo válida.")]
        [Display(Name = "Orden de trabajo")]
        public int OrdenId { get; set; }

        [Required(ErrorMessage = "La fecha de inspección es obligatoria.")]
        [Display(Name = "Fecha de inspección")]
        public DateTime Fecha { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "Debe ingresar el kilometraje del vehículo.")]
        [Range(0, int.MaxValue, ErrorMessage = "El kilometraje debe estar entre 0 y 2147483647.")]
        [Display(Name = "Kilometraje")]
        public int Kilometraje { get; set; }

        [Required(ErrorMessage = "Debe ingresar la condición general del vehículo.")]
        [StringLength(500, ErrorMessage = "La condición general no puede superar los 500 caracteres.")]
        [Display(Name = "Condición general")]
        public string CondicionGeneral { get; set; } = string.Empty;

        [ForeignKey(nameof(OrdenId))]
        public OrdenTrabajo OrdenTrabajo { get; set; } = null!;

        public ICollection<EvidenciaInspeccion> Evidencias { get; set; }
            = new List<EvidenciaInspeccion>();
    }
}