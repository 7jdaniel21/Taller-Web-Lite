namespace AutoTallerLite.Models;

public sealed class DashboardViewModel
{
    public int TotalClientes { get; init; }
    public int TotalVehiculos { get; init; }
    public int TotalMecanicos { get; init; }
    public int TotalInspecciones { get; init; }
    public int TotalObservaciones { get; init; }
    public int TotalOrdenes { get; init; }
    public int OrdenesPendientes { get; init; }
    public int OrdenesEnProceso { get; init; }
    public int OrdenesFinalizadas { get; init; }
    public int TotalServicios { get; init; }
    public int TotalFacturasEmitidas { get; init; }
    public bool HayCaiVigente { get; init; }
    public IReadOnlyList<Inspeccion> UltimasInspecciones { get; init; } = [];
}
