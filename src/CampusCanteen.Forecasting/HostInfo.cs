using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

using Microsoft.Win32;

namespace CampusCanteen.Forecasting;

/// <summary>
/// The machine the API runs on, for the forecast log (D37): read once at startup. <see cref="Label"/> is a name we
/// choose (<c>Ai:HostLabel</c>), never the computer's own name.
/// </summary>
public sealed record HostInfo(string Label, string Os, string Architecture, string Cpu, int Cores, long MemoryMb, string Runtime)
{
    [ExcludeFromCodeCoverage(Justification = "Reads the real machine; its Windows and Linux branches cannot both run in one test run (README §11).")]
    public static HostInfo Capture(string label) => new(
        label,
        RuntimeInformation.OSDescription,
        RuntimeInformation.ProcessArchitecture.ToString(),
        CpuName(),
        Environment.ProcessorCount,
        GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / (1024 * 1024),
        RuntimeInformation.FrameworkDescription);

    [ExcludeFromCodeCoverage(Justification = "Platform-specific; see Capture.")]
    private static string CpuName()
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                using var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
                return (key?.GetValue("ProcessorNameString") as string)?.Trim() ?? "unknown";
            }

            var model = File.Exists("/proc/cpuinfo")
                ? File.ReadLines("/proc/cpuinfo").FirstOrDefault(line => line.StartsWith("model name", StringComparison.Ordinal))
                : null;
            return model?.Split(':', 2)[1].Trim() ?? "unknown";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return "unknown";
        }
    }
}
