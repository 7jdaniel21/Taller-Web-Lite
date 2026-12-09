using System.ComponentModel.DataAnnotations;
using AutoTallerLite.Models;

namespace AutoTallerLite.Contracts;

public sealed class LoginRequestDto
{
    [Required(ErrorMessage = "Ingresa el usuario.")]
    [StringLength(50, ErrorMessage = "El usuario no puede superar los 50 caracteres.")]
    public string NombreUsuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa la contraseña.")]
    [StringLength(256, ErrorMessage = "La contraseña no puede superar los 256 caracteres.")]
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

public sealed class CambiarPasswordRequestDto
{
    [Required(ErrorMessage = "Ingresa tu contraseña actual.")]
    [StringLength(256)]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña actual")]
    public string PasswordActual { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa la nueva contraseña.")]
    [StringLength(256, MinimumLength = 8, ErrorMessage = "La nueva contraseña debe tener entre 8 y 256 caracteres.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contraseña")]
    public string PasswordNueva { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma la nueva contraseña.")]
    [DataType(DataType.Password)]
    [Compare(nameof(PasswordNueva), ErrorMessage = "La confirmación no coincide con la nueva contraseña.")]
    [Display(Name = "Confirmar nueva contraseña")]
    public string ConfirmarPassword { get; set; } = string.Empty;
}

public sealed class HealthResponseDto
{
    public required string Estado { get; init; }
    public required string Servicio { get; init; }
    public required bool BaseDatosConectada { get; init; }
    public required DateTime FechaUtc { get; init; }
}

public sealed class ClienteUpsertDto
{
    [Required(ErrorMessage = "Ingresa el nombre del cliente.")]
    [StringLength(120, ErrorMessage = "El nombre no puede superar los 120 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa el teléfono de contacto.")]
    [StringLength(20, ErrorMessage = "El teléfono no puede superar los 20 caracteres.")]
    public string Telefono { get; set; } = string.Empty;

    [StringLength(160, ErrorMessage = "El correo no puede superar los 160 caracteres.")]
    [EmailAddress(ErrorMessage = "Ingresa un correo electrónico válido.")]
    public string? Correo { get; set; }

    [StringLength(250, ErrorMessage = "La dirección no puede superar los 250 caracteres.")]
    public string? Direccion { get; set; }

    [StringLength(100, ErrorMessage = "La ciudad no puede superar los 100 caracteres.")]
    public string? Ciudad { get; set; }
}

public sealed class ClienteResumenDto
{
    public int ClienteId { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string Telefono { get; init; } = string.Empty;
    public string? Correo { get; init; }
    public string? Ciudad { get; init; }
    public int CantidadVehiculos { get; init; }
}

public sealed class ClienteDetalleDto
{
    public required Cliente Cliente { get; init; }
    public IReadOnlyList<Vehiculo> Vehiculos { get; init; } = [];
}

public sealed class MecanicoUpsertDto
{
    [Required(ErrorMessage = "Ingresa el nombre del mecánico.")]
    [StringLength(120, ErrorMessage = "El nombre no puede superar los 120 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa el teléfono del mecánico.")]
    [StringLength(20, ErrorMessage = "El teléfono no puede superar los 20 caracteres.")]
    public string Telefono { get; set; } = string.Empty;

    [StringLength(160, ErrorMessage = "El correo no puede superar los 160 caracteres.")]
    [EmailAddress(ErrorMessage = "Ingresa un correo electrónico válido.")]
    public string? Correo { get; set; }

    [StringLength(120, ErrorMessage = "La especialidad no puede superar los 120 caracteres.")]
    public string? Especialidad { get; set; }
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

public sealed class ConsultaAjaxResponse<T>
{
    public bool Ok { get; init; } = true;
    public int Total { get; init; }
    public string? Consulta { get; init; }
    public IReadOnlyList<T> Items { get; init; } = [];
}

public static class ConsultaTexto
{
    public static string[] ObtenerTerminos(string? q, int maxTerminos = 5) =>
        string.IsNullOrWhiteSpace(q)
            ? []
            : q.Trim()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Take(maxTerminos)
                .ToArray();
}

// =========================================================================
// Contratos Sprint 3 — Servicios, Órdenes de Trabajo, CAI y Facturación
// =========================================================================

public sealed class ServicioUpsertDto
{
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
}

public sealed class OrdenUpsertDto
{
    [Required(ErrorMessage = "Selecciona un vehículo.")]
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un vehículo válido.")]
    [Display(Name = "Vehículo")]
    public int VehiculoId { get; set; }

    [Required(ErrorMessage = "Selecciona un mecánico responsable.")]
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un mecánico válido.")]
    [Display(Name = "Mecánico asignado")]
    public int MecanicoId { get; set; }

    [Required(ErrorMessage = "Ingresa el resumen del servicio o diagnóstico.")]
    [StringLength(250, ErrorMessage = "El resumen no puede superar los 250 caracteres.")]
    [Display(Name = "Servicio / diagnóstico resumido")]
    public string Servicio { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa el costo estimado.")]
    [Range(0, 999999999.99, ErrorMessage = "Ingresa un costo válido mayor o igual a L 0.00.")]
    [Display(Name = "Costo estimado (L)")]
    public decimal Costo { get; set; }

    [Required(ErrorMessage = "Selecciona el estado de la orden.")]
    [StringLength(20)]
    [Display(Name = "Estado")]
    public string Estado { get; set; } = OrdenTrabajo.EstadoPendiente;

    [StringLength(250, ErrorMessage = "La observación no puede superar los 250 caracteres.")]
    [Display(Name = "Observación del cambio de estado (opcional)")]
    public string? ObservacionEstado { get; set; }
}

public sealed class CambiarEstadoOrdenDto
{
    [Required(ErrorMessage = "Selecciona el nuevo estado.")]
    [StringLength(20)]
    public string EstadoNuevo { get; set; } = string.Empty;

    [StringLength(250, ErrorMessage = "La observación no puede superar los 250 caracteres.")]
    public string? Observacion { get; set; }
}

public sealed class OrdenServicioCreateDto
{
    [Required(ErrorMessage = "Selecciona un servicio del catálogo.")]
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un servicio válido.")]
    [Display(Name = "Servicio del catálogo")]
    public int ServicioId { get; set; }

    [StringLength(250, ErrorMessage = "El detalle no puede superar los 250 caracteres.")]
    [Display(Name = "Detalle específico (opcional)")]
    public string? Detalle { get; set; }

    [Required(ErrorMessage = "Ingresa el costo estimado del servicio.")]
    [Range(0, 999999999.99, ErrorMessage = "Ingresa un costo válido mayor o igual a L 0.00.")]
    [Display(Name = "Costo estimado (L)")]
    public decimal CostoEstimado { get; set; }
}

public sealed class OrdenListadoDto
{
    public int OrdenId { get; init; }
    public DateTime Fecha { get; init; }
    public int VehiculoId { get; init; }
    public string VehiculoPlaca { get; init; } = string.Empty;
    public string VehiculoDescripcion { get; init; } = string.Empty;
    public int ClienteId { get; init; }
    public string ClienteNombre { get; init; } = string.Empty;
    public int MecanicoId { get; init; }
    public string MecanicoNombre { get; init; } = string.Empty;
    public string Servicio { get; init; } = string.Empty;
    public decimal Costo { get; init; }
    public string Estado { get; init; } = string.Empty;
    public int CantidadServicios { get; init; }
    public int? FacturaEmitidaId { get; init; }
}

public sealed class OrdenServicioItemDto
{
    public int OrdenServicioId { get; init; }
    public int ServicioId { get; init; }
    public string ServicioNombre { get; init; } = string.Empty;
    public string? Detalle { get; init; }
    public decimal CostoEstimado { get; init; }
}

public sealed class OrdenDetalleDto
{
    public required OrdenListadoDto Orden { get; init; }
    public IReadOnlyList<OrdenServicioItemDto> Servicios { get; init; } = [];
    public int TotalInspecciones { get; init; }
    public int TotalObservaciones { get; init; }
    public int TotalCambiosEstado { get; init; }
    public int? FacturaEmitidaId { get; init; }
    public string? NumeroFacturaEmitida { get; init; }
}

public sealed class CaiUpsertDto
{
    [Required(ErrorMessage = "Ingresa el código CAI.")]
    [StringLength(100, ErrorMessage = "El código CAI no puede superar los 100 caracteres.")]
    [Display(Name = "Código CAI")]
    public string CodigoCAI { get; set; } = string.Empty;

    [Required(ErrorMessage = "Selecciona el tipo de documento.")]
    [StringLength(30, ErrorMessage = "El tipo de documento no puede superar los 30 caracteres.")]
    [Display(Name = "Tipo de documento")]
    public string TipoDocumento { get; set; } = "01";

    [Required(ErrorMessage = "Ingresa el establecimiento (ej. 000).")]
    [RegularExpression(@"^\d{3}$", ErrorMessage = "El establecimiento debe tener exactamente 3 dígitos (ej. 000).")]
    [Display(Name = "Establecimiento")]
    public string Establecimiento { get; set; } = "000";

    [Required(ErrorMessage = "Ingresa el punto de emisión (ej. 001).")]
    [RegularExpression(@"^\d{3}$", ErrorMessage = "El punto de emisión debe tener exactamente 3 dígitos (ej. 001).")]
    [Display(Name = "Punto de emisión")]
    public string PuntoEmision { get; set; } = "001";

    [Required(ErrorMessage = "Ingresa el correlativo inicial (ej. 00000001).")]
    [RegularExpression(@"^\d{1,8}$", ErrorMessage = "El rango inicial debe contener entre 1 y 8 dígitos numéricos.")]
    [Display(Name = "Rango inicial")]
    public string RangoInicial { get; set; } = "00000001";

    [Required(ErrorMessage = "Ingresa el correlativo final (ej. 00000100).")]
    [RegularExpression(@"^\d{1,8}$", ErrorMessage = "El rango final debe contener entre 1 y 8 dígitos numéricos.")]
    [Display(Name = "Rango final")]
    public string RangoFinal { get; set; } = "00000100";

    [Required(ErrorMessage = "Ingresa la fecha límite de emisión.")]
    [DataType(DataType.Date)]
    [Display(Name = "Fecha límite de emisión")]
    public DateTime FechaLimiteEmision { get; set; } = DateTime.Today.AddMonths(6);

    [Required(ErrorMessage = "Ingresa el próximo correlativo disponible.")]
    [RegularExpression(@"^\d{1,8}$", ErrorMessage = "El correlativo debe contener entre 1 y 8 dígitos numéricos.")]
    [Display(Name = "Próximo correlativo a emitir")]
    public string CorrelativoActual { get; set; } = "00000001";

    [Required(ErrorMessage = "Selecciona el estado de la autorización.")]
    [StringLength(20)]
    [Display(Name = "Estado")]
    public string Estado { get; set; } = CAI.EstadoActivo;
}

public sealed class CaiResumenDto
{
    public int CAIId { get; init; }
    public string CodigoCAI { get; init; } = string.Empty;
    public string TipoDocumento { get; init; } = string.Empty;
    public string Establecimiento { get; init; } = string.Empty;
    public string PuntoEmision { get; init; } = string.Empty;
    public string PrefijoNumeracion { get; init; } = string.Empty;
    public string RangoInicial { get; init; } = string.Empty;
    public string RangoFinal { get; init; } = string.Empty;
    public DateTime FechaLimiteEmision { get; init; }
    public string CorrelativoActual { get; init; } = string.Empty;
    public string ProximoNumeroFactura { get; init; } = string.Empty;
    public long CorrelativosDisponibles { get; init; }
    public int FacturasEmitidas { get; init; }
    public string Estado { get; init; } = string.Empty;
    public bool EstaVencido { get; init; }
    public bool VigenteParaEmision { get; init; }
}

public sealed class DetalleFacturaCreateItemDto
{
    [Required(ErrorMessage = "Ingresa la descripción del concepto.")]
    [StringLength(250, ErrorMessage = "La descripción no puede superar los 250 caracteres.")]
    public string Descripcion { get; set; } = string.Empty;

    [Range(0.01, 999999.99, ErrorMessage = "La cantidad debe ser mayor a 0.")]
    public decimal Cantidad { get; set; } = 1m;

    [Range(0, 999999999.99, ErrorMessage = "El precio unitario debe ser mayor o igual a L 0.00.")]
    public decimal PrecioUnitario { get; set; }

    [Range(0, 999999999.99, ErrorMessage = "El descuento debe ser mayor o igual a L 0.00.")]
    public decimal Descuento { get; set; }

    [Range(0, 100, ErrorMessage = "Selecciona un porcentaje de impuesto válido.")]
    public decimal PorcentajeImpuesto { get; set; } = 15m;
}

public sealed class FacturaCreateDto
{
    [Required(ErrorMessage = "Selecciona una orden de trabajo finalizada.")]
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona una orden válida.")]
    [Display(Name = "Orden de trabajo")]
    public int OrdenId { get; set; }

    [Required(ErrorMessage = "Selecciona una autorización CAI vigente.")]
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona una autorización CAI válida.")]
    [Display(Name = "Autorización CAI")]
    public int CAIId { get; set; }

    [StringLength(20, ErrorMessage = "El RTN no puede superar los 20 caracteres.")]
    [Display(Name = "RTN del cliente (opcional)")]
    public string? RTNCliente { get; set; }

    [Required(ErrorMessage = "Ingresa el nombre o razón social en el comprobante.")]
    [StringLength(160, ErrorMessage = "El nombre no puede superar los 160 caracteres.")]
    [Display(Name = "Nombre o razón social")]
    public string NombreCliente { get; set; } = string.Empty;

    [StringLength(250, ErrorMessage = "La dirección no puede superar los 250 caracteres.")]
    [Display(Name = "Dirección fiscal (opcional)")]
    public string? DireccionCliente { get; set; }

    public List<DetalleFacturaCreateItemDto> Detalles { get; set; } = [];
}

public sealed class FacturaPreviaOrdenDto
{
    public int OrdenId { get; init; }
    public string OrdenResumen { get; init; } = string.Empty;
    public string EstadoOrden { get; init; } = string.Empty;
    public int ClienteId { get; init; }
    public string NombreCliente { get; init; } = string.Empty;
    public string VehiculoPlaca { get; init; } = string.Empty;
    public string VehiculoDescripcion { get; init; } = string.Empty;
    public int? FacturaExistenteId { get; init; }
    public IReadOnlyList<CaiResumenDto> CaisVigentes { get; init; } = [];
    public IReadOnlyList<DetalleFacturaCreateItemDto> LineasSugeridas { get; init; } = [];
}

public sealed class FacturaListadoDto
{
    public int FacturaId { get; init; }
    public string NumeroFactura { get; init; } = string.Empty;
    public DateTime FechaEmision { get; init; }
    public int OrdenId { get; init; }
    public int ClienteId { get; init; }
    public string NombreCliente { get; init; } = string.Empty;
    public string? RTNCliente { get; init; }
    public string CodigoCAI { get; init; } = string.Empty;
    public decimal Subtotal { get; init; }
    public decimal DescuentoTotal { get; init; }
    public decimal ImpuestoTotal { get; init; }
    public decimal Total { get; init; }
    public string Estado { get; init; } = string.Empty;
}

public sealed class DetalleFacturaItemDto
{
    public int DetalleFacturaId { get; init; }
    public string Descripcion { get; init; } = string.Empty;
    public decimal Cantidad { get; init; }
    public decimal PrecioUnitario { get; init; }
    public decimal Descuento { get; init; }
    public decimal Impuesto { get; init; }
    public decimal SubtotalLinea { get; init; }
}

public sealed class FacturaDetalleDto
{
    public int FacturaId { get; init; }
    public string NumeroFactura { get; init; } = string.Empty;
    public DateTime FechaEmision { get; init; }
    public string Estado { get; init; } = string.Empty;
    public int OrdenId { get; init; }
    public string OrdenServicioResumen { get; init; } = string.Empty;
    public string VehiculoPlaca { get; init; } = string.Empty;
    public string VehiculoDescripcion { get; init; } = string.Empty;
    public string MecanicoNombre { get; init; } = string.Empty;
    public int ClienteId { get; init; }
    public string NombreCliente { get; init; } = string.Empty;
    public string? RTNCliente { get; init; }
    public string? DireccionCliente { get; init; }
    public string? TelefonoCliente { get; init; }
    public int CAIId { get; init; }
    public string CodigoCAI { get; init; } = string.Empty;
    public string RangoAutorizadoTexto { get; init; } = string.Empty;
    public DateTime FechaLimiteEmisionCAI { get; init; }
    public decimal Subtotal { get; init; }
    public decimal DescuentoTotal { get; init; }
    public decimal ImpuestoTotal { get; init; }
    public decimal Total { get; init; }
    public IReadOnlyList<DetalleFacturaItemDto> Detalles { get; init; } = [];
}
