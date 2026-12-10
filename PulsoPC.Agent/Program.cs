using System.Diagnostics;
using System.Net.Http.Json;
using System.Runtime.InteropServices;
using System.Text.Json;

if (!OperatingSystem.IsWindows())
{
    Console.WriteLine("PulsoPC Agent está diseñado para Windows.");
    return;
}

var settingsPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
if (!File.Exists(settingsPath))
{
    Console.WriteLine("No se encuentra appsettings.json junto al ejecutable.");
    Console.ReadKey();
    return;
}

using var settings = JsonDocument.Parse(File.ReadAllText(settingsPath));
var root = settings.RootElement;
var serverUrl = Environment.GetEnvironmentVariable("PULSOPC_SERVER_URL")
    ?? root.GetProperty("ServerUrl").GetString();
var apiKey = Environment.GetEnvironmentVariable("PULSOPC_AGENT_KEY")
    ?? root.GetProperty("ApiKey").GetString();

if (string.IsNullOrWhiteSpace(serverUrl) || string.IsNullOrWhiteSpace(apiKey) ||
    apiKey.StartsWith("CAMBIAR_", StringComparison.OrdinalIgnoreCase))
{
    Console.WriteLine("Configura ServerUrl y ApiKey en appsettings.json.");
    Console.ReadKey();
    return;
}

var deviceId = GetOrCreateDeviceId();
using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
http.DefaultRequestHeaders.Add("X-Agent-Key", apiKey);
using var cpu = new PerformanceCounter("Processor", "% Processor Time", "_Total");
_ = cpu.NextValue();

Console.WriteLine($"PulsoPC Agent iniciado en {Environment.MachineName}.");
Console.WriteLine("Enviando métricas cada 2 segundos. Presiona Ctrl+C para salir.");

while (true)
{
    try
    {
        var metrics = CollectMetrics(deviceId, cpu);
        using var response = await http.PostAsJsonAsync($"{serverUrl.TrimEnd('/')}/api/metrics", metrics);
        if (response.IsSuccessStatusCode)
            Console.WriteLine($"{DateTime.Now:T} Enviado | CPU {metrics.CpuPercent}% | RAM {metrics.RamUsedGb:0.0}/{metrics.RamTotalGb:0.0} GB | Procesos {metrics.ProcessCount}");
        else
            Console.WriteLine($"Servidor respondió {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error de conexión/lectura: {ex.Message}");
    }

    await Task.Delay(TimeSpan.FromSeconds(2));
}

static PcMetricsPayload CollectMetrics(string deviceId, PerformanceCounter cpu)
{
    var memory = new MemoryStatus();
    if (!GlobalMemoryStatusEx(ref memory))
        throw new InvalidOperationException("No se pudo consultar la memoria RAM.");

    var totalGb = memory.TotalPhysical / 1073741824d;
    var freeGb = memory.AvailablePhysical / 1073741824d;
    var usedGb = Math.Max(0, totalGb - freeGb);

    var drives = DriveInfo.GetDrives()
        .Where(d => d.IsReady)
        .Select(d =>
        {
            var total = d.TotalSize / 1073741824d;
            var free = d.AvailableFreeSpace / 1073741824d;
            var used = Math.Max(0, total - free);
            return new PcDrivePayload
            {
                Name = d.Name.TrimEnd('\\'),
                Format = d.DriveFormat,
                TotalGb = Math.Round(total, 1),
                UsedGb = Math.Round(used, 1),
                FreeGb = Math.Round(free, 1),
                Percent = total > 0 ? Math.Clamp((int)Math.Round(used / total * 100), 0, 100) : 0
            };
        }).ToList();

    var processes = Process.GetProcesses();
    var topProcesses = processes.Select(p =>
        {
            try { return new PcProcessPayload { Name = p.ProcessName, MemoryMb = Math.Round(p.WorkingSet64 / 1048576d, 1) }; }
            catch { return null; }
        })
        .Where(p => p is not null)
        .OrderByDescending(p => p!.MemoryMb)
        .Take(5)
        .Cast<PcProcessPayload>()
        .ToList();

    return new PcMetricsPayload
    {
        DeviceId = deviceId,
        DeviceName = Environment.MachineName,
        OperatingSystem = RuntimeInformation.OSDescription,
        Architecture = RuntimeInformation.OSArchitecture.ToString(),
        LogicalCores = Environment.ProcessorCount,
        CpuPercent = Math.Clamp((int)Math.Round(cpu.NextValue()), 0, 100),
        RamTotalGb = Math.Round(totalGb, 1),
        RamUsedGb = Math.Round(usedGb, 1),
        RamAvailableGb = Math.Round(freeGb, 1),
        ProcessCount = processes.Length,
        TopProcesses = topProcesses,
        Drives = drives,
        CapturedAt = DateTimeOffset.UtcNow
    };
}

static string GetOrCreateDeviceId()
{
    var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PulsoPC");
    Directory.CreateDirectory(folder);
    var path = Path.Combine(folder, "device-id.txt");
    if (File.Exists(path)) return File.ReadAllText(path).Trim();

    var id = Guid.NewGuid().ToString("N");
    File.WriteAllText(path, id);
    return id;
}

[StructLayout(LayoutKind.Sequential)]
struct MemoryStatus
{
    public uint Length;
    public uint MemoryLoad;
    public ulong TotalPhysical;
    public ulong AvailablePhysical;
    public ulong TotalPageFile;
    public ulong AvailablePageFile;
    public ulong TotalVirtual;
    public ulong AvailableVirtual;
    public ulong AvailableExtendedVirtual;

    public MemoryStatus() => Length = (uint)Marshal.SizeOf<MemoryStatus>();
}

[DllImport("kernel32.dll", SetLastError = true)]
static extern bool GlobalMemoryStatusEx(ref MemoryStatus buffer);

sealed class PcMetricsPayload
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
    public List<PcProcessPayload> TopProcesses { get; set; } = [];
    public List<PcDrivePayload> Drives { get; set; } = [];
    public DateTimeOffset CapturedAt { get; set; }
}
sealed class PcProcessPayload
{
    public string Name { get; set; } = "";
    public double MemoryMb { get; set; }
}
sealed class PcDrivePayload
{
    public string Name { get; set; } = "";
    public string Format { get; set; } = "";
    public double TotalGb { get; set; }
    public double UsedGb { get; set; }
    public double FreeGb { get; set; }
    public int Percent { get; set; }
}
