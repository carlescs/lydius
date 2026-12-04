using System.Diagnostics;

namespace VulnerableApp.Tools;

public static class Shell
{
    public static Process? Archive(string folder) =>
        Process.Start(new ProcessStartInfo { FileName = "/bin/sh", Arguments = $"-c \"tar czf backup.tgz {folder}\"" });

    public static Process? Log(string branch) => Process.Start("git", "log " + branch);

    // Safe: each value is its own argument.
    public static Process? Show(string commit)
    {
        var startInfo = new ProcessStartInfo("git");
        startInfo.ArgumentList.Add("show");
        startInfo.ArgumentList.Add(commit);
        return Process.Start(startInfo);
    }
}
