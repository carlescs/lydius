namespace Lydius.Cli;

/// <summary>Process exit codes. CI pipelines rely on these, so treat them as a public contract.</summary>
internal static class ExitCodes
{
    public const int Success = 0;

    /// <summary>The scan ran and the quality gate failed.</summary>
    public const int GateFailed = 1;

    /// <summary>The scan could not run (bad arguments, missing workspace, server unreachable, ...).</summary>
    public const int Error = 2;
}
