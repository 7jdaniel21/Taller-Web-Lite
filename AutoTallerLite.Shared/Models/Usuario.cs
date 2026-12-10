using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutoTallerLite.Models
{
    [Table("Usuarios")]
    public class Usuario
    {
        public const string RolAdministrador = "Administrador";
        public const string RolMecanico = "Mecanico";
        public const string RolCliente = "Cliente";

        public static readonly IReadOnlyList<string> RolesPermitidos =
        [
            RolAdministrador,
            RolMecanico,
            RolCliente
        ];

        [Key]
        public int UsuarioId { get; set; }

        [Required]
        [StringLength(50)]
        public string NombreUsuario { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string Rol { get; set; } = RolAdministrador;

        public bool Activo { get; set; } = true;

        public int? ClienteId { get; set; }

        public int? MecanicoId { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        [ForeignKey(nameof(ClienteId))]
        public Cliente? Cliente { get; set; }

        [ForeignKey(nameof(MecanicoId))]
        public Mecanico? Mecanico { get; set; }

        public static string ObtenerEtiquetaRol(string? rol) => rol switch
        {
            RolAdministrador => "Administrador del taller",
            RolMecanico => "Mecánico técnico",
            RolCliente => "Cliente",
            _ => rol ?? "Usuario"
        };
    }
}
