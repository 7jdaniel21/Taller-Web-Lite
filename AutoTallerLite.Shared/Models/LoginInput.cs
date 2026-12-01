using System.ComponentModel.DataAnnotations;

namespace AutoTallerLite.Models;

public sealed class LoginInput
{
    [Required(ErrorMessage = "Ingresa el usuario.")]
    [StringLength(50)]
    [Display(Name = "Usuario")]
    public string NombreUsuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa la contraseña.")]
    [StringLength(256)]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}
