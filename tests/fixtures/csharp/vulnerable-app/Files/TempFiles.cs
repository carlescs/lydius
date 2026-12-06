namespace VulnerableApp.Files;

public static class TempFiles
{
    // Insecure: a predictable name in the shared temp folder, and the file is never removed.
    public static string NewExport() => Path.GetTempFileName();

    // Safe: a random name inside a directory only this process creates.
    public static string NewPrivateExport(string directory) => Path.Combine(directory, Path.GetRandomFileName());
}
