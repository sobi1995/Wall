using System.Diagnostics;

namespace Wall.Core.Services;

public sealed class ProcessUsageService
{
    private readonly Process _process = Process.GetCurrentProcess();
    private TimeSpan _lastCpu = Process.GetCurrentProcess().TotalProcessorTime;
    private DateTime _lastSample = DateTime.UtcNow;

    public UsageSample Sample()
    {
        _process.Refresh();
        var now = DateTime.UtcNow;
        var cpu = _process.TotalProcessorTime;
        var elapsed = (now - _lastSample).TotalMilliseconds;
        var cpuMs = (cpu - _lastCpu).TotalMilliseconds;
        _lastCpu = cpu;
        _lastSample = now;

        var percent = elapsed <= 0
            ? 0
            : Math.Clamp(cpuMs / (elapsed * Math.Max(1, Environment.ProcessorCount)) * 100.0, 0, 100);

        return new UsageSample(percent, _process.WorkingSet64);
    }
}

public readonly record struct UsageSample(double CpuPercent, long RamBytes);
