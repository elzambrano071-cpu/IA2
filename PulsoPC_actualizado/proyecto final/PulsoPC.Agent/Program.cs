using System.Diagnostics;
using System.Net.Http.Json;
using System.Runtime.InteropServices;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine("====================================");
Console.WriteLine("        PULSOPC - AGENTE LOCAL");
Console.WriteLine("====================================");
Console.Write("URL de PulsoPC (ej. https://pulsopc-3.onrender.com): ");
var server = (Console.ReadLine() ?? "").Trim().TrimEnd('/');
if (!Uri.TryCreate(server, UriKind.Absolute, out var serverUri) ||
    (serverUri.Scheme != Uri.UriSchemeHttps && serverUri.Scheme != Uri.UriSchemeHttp))
{
    Console.WriteLine("URL no válida. Cierra esta ventana y vuelve a ejecutar el agente.");
    return;
}

Console.Write("Pega el código de conexión mostrado en tu navegador: ");
var token = (Console.ReadLine() ?? "").Trim();
if (!Guid.TryParse(token, out _))
{
    Console.WriteLine("El código no es válido. Copia el código completo desde PulsoPC.");
    return;
}

if (!OperatingSystem.IsWindows())
{
    Console.WriteLine("Este agente está preparado para Windows 11.");
    return;
}

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
using var cpu = new PerformanceCounter("Processor", "% Processor Time", "_Total");
_ = cpu.NextValue();

Console.WriteLine();
Console.WriteLine("Agente iniciado. Enviando métricas cada 2 segundos.");
Console.WriteLine("Deja esta ventana abierta mientras utilizas PulsoPC.");
Console.WriteLine("Presiona Ctrl+C para detenerlo.");
Console.WriteLine();

while (true)
{
    try
    {
        var cpuPercent = Math.Clamp(cpu.NextValue(), 0, 100);
        var memory = ReadMemory();
        var drives = DriveInfo.GetDrives()
            .Where(d => d.IsReady && d.DriveType == DriveType.Fixed)
            .Select(d =>
            {
                var total = d.TotalSize / 1073741824d;
                var free = d.AvailableFreeSpace / 1073741824d;
                var used = Math.Max(0, total - free);
                return new DriveDto
                {
                    Name = d.Name.TrimEnd('\\'),
                    Format = d.DriveFormat,
                    TotalGb = Math.Round(total, 1),
                    UsedGb = Math.Round(used, 1),
                    FreeGb = Math.Round(free, 1),
                    Percent = total > 0 ? Math.Round(used / total * 100, 1) : 0
                };
            }).ToList();

        var processes = Process.GetProcesses();
        var top = processes.Select(p =>
            {
                try { return new ProcessDto { Name = p.ProcessName, MemoryMb = Math.Round(p.WorkingSet64 / 1048576d, 1) }; }
                catch { return null; }
            })
            .Where(p => p != null)
            .OrderByDescending(p => p!.MemoryMb)
            .Take(5)
            .Cast<ProcessDto>()
            .ToList();

        var data = new TelemetryDto
        {
            ComputerName = Environment.MachineName,
            OperatingSystem = $"{RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})",
            LogicalProcessors = Environment.ProcessorCount,
            CpuPercent = Math.Round(cpuPercent, 1),
            RamTotalGb = Math.Round(memory.TotalGb, 1),
            RamUsedGb = Math.Round(memory.UsedGb, 1),
            RamAvailableGb = Math.Round(memory.AvailableGb, 1),
            RamPercent = memory.TotalGb > 0 ? Math.Round(memory.UsedGb / memory.TotalGb * 100, 1) : 0,
            ProcessCount = processes.Length,
            Drives = drives,
            TopProcesses = top,
            TimestampUtc = DateTime.UtcNow
        };

        using var response = await http.PostAsJsonAsync($"{server}/api/telemetry/{token}", data);
        response.EnsureSuccessStatusCode();
        Console.Write($"\r[{DateTime.Now:HH:mm:ss}] Datos enviados · CPU {data.CpuPercent:0}% · RAM {data.RamPercent:0}% · Procesos {data.ProcessCount}       ");
        foreach (var p in processes) p.Dispose();
    }
    catch (Exception ex)
    {
        Console.Write($"\r[{DateTime.Now:HH:mm:ss}] Sin conexión: {ex.Message}                         ");
    }

    await Task.Delay(2000);
}

static (double TotalGb, double UsedGb, double AvailableGb) ReadMemory()
{
    var status = new NativeMemory.MemoryStatusEx { Length = (uint)Marshal.SizeOf<NativeMemory.MemoryStatusEx>() };
    if (!NativeMemory.GlobalMemoryStatusEx(ref status)) return (0, 0, 0);
    var total = status.TotalPhys / 1073741824d;
    var available = status.AvailPhys / 1073741824d;
    return (total, Math.Max(0, total - available), available);
}

static class NativeMemory
{
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    public struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhys;
        public ulong AvailPhys;
        public ulong TotalPageFile;
        public ulong AvailPageFile;
        public ulong TotalVirtual;
        public ulong AvailVirtual;
        public ulong AvailExtendedVirtual;
    }
}

sealed class TelemetryDto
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
    public List<DriveDto> Drives { get; set; } = new();
    public List<ProcessDto> TopProcesses { get; set; } = new();
    public DateTime TimestampUtc { get; set; }
}

sealed class DriveDto
{
    public string Name { get; set; } = "";
    public string Format { get; set; } = "";
    public double TotalGb { get; set; }
    public double UsedGb { get; set; }
    public double FreeGb { get; set; }
    public double Percent { get; set; }
}

sealed class ProcessDto
{
    public string Name { get; set; } = "";
    public double MemoryMb { get; set; }
}
