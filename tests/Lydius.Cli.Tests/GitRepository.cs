using System.Diagnostics;

namespace Lydius.Cli.Tests;

/// <summary>A temporary git repository with one commit on the given branch.</summary>
internal sealed class GitRepository : IDisposable
{
    private GitRepository(string path) => Path = path;

    public string Path { get; }

    public string HeadCommit { get; private set; } = string.Empty;

    public static async Task<GitRepository> CreateAsync(string branch)
    {
        var repo = new GitRepository(Directory.CreateTempSubdirectory("lydius-git-").FullName);
        await repo.GitAsync("init", "--quiet", "--initial-branch", branch);
        await File.WriteAllTextAsync(System.IO.Path.Combine(repo.Path, "README.md"), "test");
        await repo.GitAsync("add", ".");
        await repo.GitAsync("-c", "user.name=Test", "-c", "user.email=test@example.invalid", "-c", "commit.gpgsign=false", "commit", "--quiet", "-m", "init");
        repo.HeadCommit = await repo.GitAsync("rev-parse", "HEAD");
        return repo;
    }

    /// <returns>Trimmed standard output. Throws when git exits with an error.</returns>
    public async Task<string> GitAsync(params string[] arguments)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = Path, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        var output = await process.StandardOutput.ReadToEndAsync();
        var error = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return process.ExitCode == 0
            ? output.Trim()
            : throw new InvalidOperationException($"git {string.Join(' ', arguments)} failed: {error}");
    }

    public void Dispose()
    {
        // Git writes its objects read-only, which Windows refuses to delete.
        foreach (var file in new DirectoryInfo(Path).EnumerateFiles("*", SearchOption.AllDirectories))
        {
            file.Attributes = FileAttributes.Normal;
        }

        Directory.Delete(Path, recursive: true);
    }
}
