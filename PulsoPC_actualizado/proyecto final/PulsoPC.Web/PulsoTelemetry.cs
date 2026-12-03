using System.Collections.Concurrent;

namespace PulsoPC.Web;

public sealed class PulsoTelemetry
{
    public string ComputerName { get; set; } = "";
    public string OperatingSystem { get; set; } = "";
    public int LogicalProcessors { get; set; }
    public double CpuPercent { get; set; }
    public double RamTotalGb { get; set; }
    public double RamUsedGb { get; set; }
    public double RamAvailableGb { get; set; }
    public double RamPercent { get; set; }
    public int ProcessCount { get; set; }
    public List<PulsoDrive> Drives { get; set; } = new();
    public List<PulsoProcess> TopProcesses { get; set; } = new();
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
}

public sealed class PulsoDrive
{
    public string Name { get; set; } = "";
    public string Format { get; set; } = "";
    public double TotalGb { get; set; }
    public double UsedGb { get; set; }
    public double FreeGb { get; set; }
    public double Percent { get; set; }
}

public sealed class PulsoProcess
{
    public string Name { get; set; } = "";
    public double MemoryMb { get; set; }
}

public static class PulsoTelemetryStore
{
    private static readonly ConcurrentDictionary<string, PulsoTelemetry> Latest = new();

    public static bool IsValidToken(string? token) => Guid.TryParse(token, out _);

    public static void Update(string token, PulsoTelemetry telemetry)
    {
        telemetry.TimestampUtc = DateTime.UtcNow;
        Latest[token] = telemetry;
    }

    public static PulsoTelemetry? Get(string token) =>
        Latest.TryGetValue(token, out var telemetry) ? telemetry : null;
}
