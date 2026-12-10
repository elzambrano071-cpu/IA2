using System.Collections.Concurrent;
using PulsoPC.Web.Models;

namespace PulsoPC.Web.Services;

// Almacén temporal en memoria: conserva la última lectura recibida por equipo.
public sealed class PcMetricsStore
{
    private readonly ConcurrentDictionary<string, PcMetrics> _latest = new();

    public void Update(PcMetrics metrics) => _latest[metrics.DeviceId] = metrics;

    public PcMetrics? GetLatest() =>
        _latest.Values.OrderByDescending(x => x.CapturedAt).FirstOrDefault();
}
