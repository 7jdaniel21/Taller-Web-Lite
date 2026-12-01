using System.ComponentModel.DataAnnotations;

namespace AutoTallerLite.Contracts;

public sealed class LoginRequestDto
{
    [Required]
    [StringLength(50)]
    public string NombreUsuario { get; set; } = string.Empty;

    [Required]
    [StringLength(256)]
    public string Password { get; set; } = string.Empty;
}

public sealed class LoginResponseDto
{
    public required string Token { get; init; }
    public required DateTime ExpiraEnUtc { get; init; }
    public required int UsuarioId { get; init; }
    public required string NombreUsuario { get; init; }
    public required string Rol { get; init; }
}

public sealed class ClienteUpsertDto
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(120)]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El teléfono es obligatorio.")]
    [StringLength(20)]
    public string Telefono { get; set; } = string.Empty;

    [StringLength(160)]
    [EmailAddress(ErrorMessage = "Ingresa un correo electrónico válido.")]
    public string? Correo { get; set; }
}

public sealed class MecanicoUpsertDto
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(120)]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El teléfono es obligatorio.")]
    [StringLength(20)]
    public string Telefono { get; set; } = string.Empty;
}

public sealed class InspeccionCreateDto
{
    [Required(ErrorMessage = "Debe seleccionar una orden de trabajo.")]
    [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar una orden de trabajo válida.")]
    public int OrdenId { get; set; }

    [Required(ErrorMessage = "Debe ingresar el kilometraje del vehículo.")]
    [Range(0, int.MaxValue, ErrorMessage = "El kilometraje debe estar entre 0 y 2147483647.")]
    public int Kilometraje { get; set; }

    [Required(ErrorMessage = "Debe ingresar la condición general del vehículo.")]
    [StringLength(500, ErrorMessage = "La condición general no puede superar los 500 caracteres.")]
    public string CondicionGeneral { get; set; } = string.Empty;
}

public sealed class ObservacionCreateDto
{
    [Required(ErrorMessage = "Debe seleccionar una orden de trabajo.")]
    [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar una orden de trabajo válida.")]
    public int OrdenId { get; set; }

    [Required(ErrorMessage = "Debe ingresar una observación.")]
    [StringLength(500, ErrorMessage = "La descripción no puede superar los 500 caracteres.")]
    public string Descripcion { get; set; } = string.Empty;
}

public sealed class OrdenResumenDto
{
    public int OrdenId { get; set; }
    public string Descripcion { get; set; } = string.Empty;
}

