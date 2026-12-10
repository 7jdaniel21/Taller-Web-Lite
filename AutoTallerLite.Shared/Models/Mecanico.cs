using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutoTallerLite.Models
{
    [Table("Mecanicos")]
    public class Mecanico
    {
        [Key]
        public int MecanicoId { get; set; }

        [Required(ErrorMessage = "Ingresa el nombre del mecánico.")]
        [StringLength(120, ErrorMessage = "El nombre no puede superar los 120 caracteres.")]
        [Display(Name = "Nombre completo")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresa el teléfono del mecánico.")]
        [StringLength(20, ErrorMessage = "El teléfono no puede superar los 20 caracteres.")]
        [Display(Name = "Teléfono")]
        public string Telefono { get; set; } = string.Empty;

        [StringLength(160, ErrorMessage = "El correo no puede superar los 160 caracteres.")]
        [EmailAddress(ErrorMessage = "Ingresa un correo electrónico válido.")]
        [Display(Name = "Correo electrónico")]
        public string? Correo { get; set; }

        [StringLength(120, ErrorMessage = "La especialidad no puede superar los 120 caracteres.")]
        public string? Especialidad { get; set; }
    }
}
