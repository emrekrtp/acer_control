using System.Runtime.InteropServices;

namespace AcerKontrol.SystemControl;

public sealed record GpuMetrics(int? TempC, int? UsagePercent, double? PowerWatts);

/// <summary>NVIDIA NVML (nvml.dll) üzerinden canlı GPU sıcaklığı, kullanımı ve güç tüketimini okur. İstisna atmaz.</summary>
public sealed class NvmlGpuMonitor : IDisposable
{
    private const uint NvmlTemperatureGpu = 0;
    private readonly object sync = new();
    private bool initialized;
    private bool unavailable;
    private IntPtr device;

    public GpuMetrics? TryRead()
    {
        lock (sync)
        {
            if (unavailable) return null;

            if (!initialized && !TryInit())
            {
                unavailable = true;
                return null;
            }

            try
            {
                if (device == IntPtr.Zero && nvmlDeviceGetHandleByIndex_v2(0, out device) != 0)
                    return null;

                int? temp = nvmlDeviceGetTemperature(device, NvmlTemperatureGpu, out var t) == 0 && t is > 0 and < 130
                    ? (int)t
                    : null;

                int? usage = nvmlDeviceGetUtilizationRates(device, out var util) == 0 && util.Gpu <= 100
                    ? (int)util.Gpu
                    : null;

                double? watts = nvmlDeviceGetPowerUsage(device, out var mw) == 0 && mw > 0
                    ? Math.Round(mw / 1000.0, 1)
                    : null;

                return temp is null && usage is null && watts is null
                    ? null
                    : new GpuMetrics(temp, usage, watts);
            }
            catch
            {
                return null;
            }
        }
    }

    private bool TryInit()
    {
        try
        {
            if (nvmlInit_v2() != 0) return false;
            initialized = true;
            nvmlDeviceGetHandleByIndex_v2(0, out device);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public void Dispose()
    {
        lock (sync)
        {
            if (!initialized) return;
            try { nvmlShutdown(); } catch { }
            initialized = false;
            device = IntPtr.Zero;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NvmlUtilization
    {
        public uint Gpu;
        public uint Memory;
    }

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlInit_v2();

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlShutdown();

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlDeviceGetTemperature(IntPtr device, uint sensorType, out uint temp);

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlDeviceGetUtilizationRates(IntPtr device, out NvmlUtilization utilization);

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlDeviceGetPowerUsage(IntPtr device, out uint power);
}
