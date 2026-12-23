using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Lydius.Testing;

/// <summary>Restores a project a test wrote, with the .NET installation that runs the test (never one found through PATH).</summary>
internal static class DotnetRestore
{
    /// <summary>The runtime is in <c>&lt;root&gt;/shared/Microsoft.NETCore.App/&lt;version&gt;</c>, the host in <c>&lt;root&gt;</c>.</summary>
    private static readonly string Host = Path.GetFullPath(Path.Combine(
        RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..", OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet"));

    /// <param name="project">The project file, absolute.</param>
    public static async Task RunAsync(string project, CancellationToken ct)
    {
        using var process = Process.Start(new ProcessStartInfo(Host, ["restore", project])
        {
            WorkingDirectory = Path.GetDirectoryName(project),
            RedirectStandardOutput = true,
        })!;
        var output = await process.StandardOutput.ReadToEndAsync(ct);
        await process.WaitForExitAsync(ct);
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"dotnet restore failed: {output}");
        }
    }
}
