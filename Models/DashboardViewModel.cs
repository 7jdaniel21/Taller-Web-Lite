namespace AutoTallerLite.Models;

public sealed class DashboardViewModel
{
    public int TotalClientes { get; init; }
    public int TotalVehiculos { get; init; }
    public int TotalMecanicos { get; init; }
    public int TotalInspecciones { get; init; }
    public int TotalObservaciones { get; init; }
    public IReadOnlyList<Inspeccion> UltimasInspecciones { get; init; } = [];
}

