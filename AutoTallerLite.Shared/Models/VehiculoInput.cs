using System.ComponentModel.DataAnnotations;
using AutoTallerLite.Validation;

namespace AutoTallerLite.Models;

public sealed class VehiculoInput
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un propietario.")]
    [Display(Name = "Propietario")]
    public int ClienteId { get; set; }

    [Required(ErrorMessage = "Ingresa la placa.")]
    [StringLength(15, ErrorMessage = "La placa no puede superar los 15 caracteres.")]
    [PlacaVehiculo]
    [Display(Name = "Número de placa")]
    public string Placa { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa la marca.")]
    [StringLength(60, ErrorMessage = "La marca no puede superar los 60 caracteres.")]
    [TextoSeguro]
    [Display(Name = "Marca")]
    public string Marca { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa el modelo.")]
    [StringLength(60, ErrorMessage = "El modelo no puede superar los 60 caracteres.")]
    [TextoSeguro]
    [Display(Name = "Modelo")]
    public string Modelo { get; set; } = string.Empty;

    [Range(1950, 2030, ErrorMessage = "Ingresa un año válido entre 1950 y 2030.")]
    [Display(Name = "Año")]
    public int Anio { get; set; }
}
