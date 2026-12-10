namespace PulsoPC.Web.Models;

public sealed class PcMetrics
{
    public string DeviceId { get; set; } = "";
    public string DeviceName { get; set; } = "";
    public string OperatingSystem { get; set; } = "";
    public string Architecture { get; set; } = "";
    public int LogicalCores { get; set; }
    public int CpuPercent { get; set; }
    public double RamTotalGb { get; set; }
    public double RamUsedGb { get; set; }
    public double RamAvailableGb { get; set; }
    public int ProcessCount { get; set; }
    public List<PcProcessMetric> TopProcesses { get; set; } = [];
    public List<PcDriveMetric> Drives { get; set; } = [];
    public DateTimeOffset CapturedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class PcProcessMetric
{
    public string Name { get; set; } = "";
    public double MemoryMb { get; set; }
}

public sealed class PcDriveMetric
{
    public string Name { get; set; } = "";
    public string Format { get; set; } = "";
    public double TotalGb { get; set; }
    public double UsedGb { get; set; }
    public double FreeGb { get; set; }
    public int Percent { get; set; }
}
