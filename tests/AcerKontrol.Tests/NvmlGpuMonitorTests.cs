using AcerKontrol.SystemControl;
using Xunit;

namespace AcerKontrol.Tests;

public sealed class NvmlGpuMonitorTests
{
    [Fact]
    public void TryRead_NeverThrows_AndReturnsValidRangeWhenAvailable()
    {
        using var monitor = new NvmlGpuMonitor();
        var metrics = monitor.TryRead();

        if (metrics is not null)
        {
            if (metrics.TempC is int t) Assert.InRange(t, 1, 129);
            if (metrics.UsagePercent is int u) Assert.InRange(u, 0, 100);
            if (metrics.PowerWatts is double w) Assert.True(w > 0);
        }
    }
}
