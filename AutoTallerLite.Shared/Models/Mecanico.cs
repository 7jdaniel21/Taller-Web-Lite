using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AutoTallerLite.Validation;

namespace AutoTallerLite.Models
{
    [Table("Mecanicos")]
    public class Mecanico
    {
        [Key]
        public int MecanicoId { get; set; }

        [Required(ErrorMessage = "Ingresa el DNI del mecánico.")]
        [StringLength(13, MinimumLength = 13, ErrorMessage = "El DNI debe tener exactamente 13 dígitos.")]
        [DniHonduras]
        [Display(Name = "DNI")]
        public string DNI { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresa el nombre del mecánico.")]
        [StringLength(120, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 120 caracteres.")]
        [NombrePersona]
        [Display(Name = "Nombre completo")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresa el teléfono del mecánico.")]
        [StringLength(20, ErrorMessage = "El teléfono no puede superar los 20 caracteres.")]
        [TelefonoValido]
        [Display(Name = "Teléfono")]
        public string Telefono { get; set; } = string.Empty;

        [StringLength(160, ErrorMessage = "El correo no puede superar los 160 caracteres.")]
        [EmailAddress(ErrorMessage = "Ingresa un correo electrónico válido.")]
        [TextoSeguro]
        [Display(Name = "Correo electrónico")]
        public string? Correo { get; set; }

        [Required(ErrorMessage = "Ingresa el domicilio del mecánico.")]
        [StringLength(250, MinimumLength = 5, ErrorMessage = "El domicilio debe tener entre 5 y 250 caracteres.")]
        [TextoSeguro]
        [Display(Name = "Domicilio")]
        public string? Domicilio { get; set; }

        [StringLength(120, ErrorMessage = "La especialidad no puede superar los 120 caracteres.")]
        [TextoSeguro]
        [Display(Name = "Especialidad")]
        public string? Especialidad { get; set; }
    }
}
