namespace Auth0rize.Application.DTOs.Responses;

public sealed class DashboardChartPointResponse
{
    public DateTime Date { get; init; }
    public int Count { get; init; }
}

public sealed class DashboardActivityStatsResponse
{
    /// <summary>Sesiones (LOGIN_SUCCESS / LOGIN_FAILED) de los últimos 7 días.</summary>
    public List<DashboardChartPointResponse> SessionsByDay { get; init; } = new();

    /// <summary>Sesiones de los últimos 7 meses (incluye el mes actual).</summary>
    public List<DashboardChartPointResponse> SessionsByMonth { get; init; } = new();

    /// <summary>Usuarios registrados por mes en los últimos 7 meses.</summary>
    public List<DashboardChartPointResponse> UsersByMonth { get; init; } = new();
}
