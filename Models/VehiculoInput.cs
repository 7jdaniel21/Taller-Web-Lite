using System.ComponentModel.DataAnnotations;

namespace AutoTallerLite.Models;

public sealed class VehiculoInput
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un propietario.")]
    [Display(Name = "Propietario")]
    public int ClienteId { get; set; }

    [Required(ErrorMessage = "Ingresa la placa.")]
    [StringLength(15)]
    public string Placa { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa la marca.")]
    [StringLength(60)]
    public string Marca { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa el modelo.")]
    [StringLength(60)]
    public string Modelo { get; set; } = string.Empty;

    [Range(1, 9999, ErrorMessage = "Ingresa un año válido.")]
    [Display(Name = "Año")]
    public int Anio { get; set; }
}
