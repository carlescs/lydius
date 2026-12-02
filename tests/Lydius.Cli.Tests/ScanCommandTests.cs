using System.CommandLine;

namespace Lydius.Cli.Tests;

public sealed class ScanCommandTests
{
    [Fact]
    public async Task Scan_of_existing_directory_succeeds()
    {
        var (exitCode, output, _) = await RunAsync("scan", "--path", AppContext.BaseDirectory);

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Contains("Scanning", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Scan_of_missing_directory_returns_error()
    {
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        var (exitCode, _, error) = await RunAsync("scan", "--path", missing);

        Assert.Equal(ExitCodes.Error, exitCode);
        Assert.Contains("Directory not found", error, StringComparison.Ordinal);
    }

    private static async Task<(int ExitCode, string Output, string Error)> RunAsync(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var configuration = new InvocationConfiguration { Output = output, Error = error };

        var exitCode = await LydiusCommandLine.Create().Parse(args).InvokeAsync(configuration, TestContext.Current.CancellationToken);

        return (exitCode, output.ToString(), error.ToString());
    }
}
