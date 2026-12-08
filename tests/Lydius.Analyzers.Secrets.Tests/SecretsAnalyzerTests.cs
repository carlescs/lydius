using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Testing;

namespace Lydius.Analyzers.Secrets.Tests;

public sealed class SecretsAnalyzerTests : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory("lydius-secrets-").FullName;

    [Fact]
    public async Task Fixture_reports_real_secrets_and_respects_gitignore_allowlist_and_markers()
    {
        CopyFixture();

        var result = await ScanAsync();

        Assert.Equal(
            [
                ("config/appsettings.json", 4, "secret/generic"),
                ("config/appsettings.json", 7, "secret/aws-access-key-id"),
                ("config/appsettings.json", 8, "secret/aws-secret-access-key"),
                ("deploy/deploy-key.pem", 1, "secret/private-key"),
                ("src/PaymentClient.cs", 5, "secret/stripe-secret-key"),
            ],
            result.Findings.Select(f => (f.Location.FilePath, f.Location.StartLine ?? 0, f.RuleId)));
        Assert.All(result.Findings, f => Assert.Equal(FindingKind.Secret, f.Kind));
        Assert.Equal(1, result.Allowed);
        Assert.Empty(result.Problems);

        // .gitignore, config, deploy key, client, docs; not local.secrets (ignored), samples (allow-listed) or the allowlist.
        Assert.Equal(5, result.FilesScanned);
    }

    [Fact]
    public async Task Never_reveals_the_secret()
    {
        CopyFixture();

        var result = await ScanAsync();

        var secrets = FakeSecrets.All.Values.SelectMany(v => v.Split('\n')).Where(v => v.Length >= 8).ToList();
        foreach (var finding in result.Findings)
        {
            Assert.DoesNotContain(secrets, s => finding.Message.Contains(s, StringComparison.Ordinal));
        }

        Assert.Contains("'DbPassword'", result.Findings[0].Message, StringComparison.Ordinal);
        Assert.StartsWith("Private key found.", result.Findings[3].Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Fingerprints_survive_moved_lines_but_not_a_new_value_or_file()
    {
        var token = FakeSecrets.Get("github-token");
        Write("a.txt", $"token: {token}");
        var before = (await ScanAsync()).Findings.Single().Fingerprint;

        Write("a.txt", $"\n\n// moved down\ntoken: {token}");
        var moved = (await ScanAsync()).Findings.Single();
        Write("a.txt", $"token: {token[..^4]}AbCd");
        var changed = (await ScanAsync()).Findings.Single().Fingerprint;
        File.Delete(Path.Combine(root, "a.txt"));
        Write("b.txt", $"token: {token}");
        var otherFile = (await ScanAsync()).Findings.Single().Fingerprint;

        Assert.Equal(before, moved.Fingerprint);
        Assert.Equal(4, moved.Location.StartLine);
        Assert.NotEqual(before, changed);
        Assert.NotEqual(before, otherFile);
    }

    [Fact]
    public async Task The_same_secret_twice_in_a_file_is_one_finding()
    {
        var token = FakeSecrets.Get("npm-token");
        Write("a.txt", $"{token}\n{token}\n");

        var finding = Assert.Single((await ScanAsync()).Findings);

        Assert.Equal(1, finding.Location.StartLine);
    }

    [Fact]
    public async Task Allowlist_fingerprints_accept_one_finding()
    {
        Write("a.txt", $"{FakeSecrets.Get("npm-token")}\n{FakeSecrets.Get("google-api-key")}\n");
        var npm = (await ScanAsync()).Findings.Single(f => f.RuleId == "secret/npm-token");
        Write(SecretsAllowlist.FileName, $"# reviewed\n{npm.Fingerprint.Value} # demo token\n");

        var result = await ScanAsync();

        Assert.Equal(["secret/google-api-key"], result.Findings.Select(f => f.RuleId));
        Assert.Equal(1, result.Allowed);
    }

    [Fact]
    public async Task Skips_binary_and_large_files()
    {
        var token = FakeSecrets.Get("github-token");
        Write("logo.png", token);
        File.WriteAllBytes(Path.Combine(root, "data.bin"), [.. System.Text.Encoding.UTF8.GetBytes(token), 0, 1, 2]);
        Write("bundle.js", token + new string(' ', SecretsAnalyzer.MaxFileBytes));

        var result = await ScanAsync();

        Assert.Empty(result.Findings);
        Assert.Equal(0, result.FilesScanned);
    }

    [Fact]
    public async Task Exclude_globs_apply()
    {
        Write("samples/a.txt", FakeSecrets.Get("github-token"));

        var result = await new SecretsAnalyzer(TestRules.All).ScanAsync(
            new Workspace(root), new AnalyzerOptions { Exclude = ["samples/**"] }, TestContext.Current.CancellationToken);

        Assert.Empty(result.Findings);
    }

    [Fact]
    public void Allowlist_parses_globs_fingerprints_and_comments()
    {
        var fingerprint = new string('a', 64);
        var allowlist = SecretsAllowlist.Parse($"# comment\n/tests/fixtures/**\r\n\n{fingerprint.ToUpperInvariant()}  # ok\n");

        Assert.True(allowlist.AllowsPath("tests/fixtures/x/y.json"));
        Assert.False(allowlist.AllowsPath("src/y.json"));
        Assert.Contains(fingerprint, allowlist.Fingerprints);
        Assert.False(SecretsAllowlist.Empty.AllowsPath("anything"));
    }

    public void Dispose() => Directory.Delete(root, recursive: true);

    private Task<SecretsResult> ScanAsync() =>
        new SecretsAnalyzer(TestRules.All).ScanAsync(new Workspace(root), AnalyzerOptions.Default, TestContext.Current.CancellationToken);

    private void CopyFixture()
    {
        var source = TestPaths.Fixture("secrets", "app");
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(source, file);
            Write(relative == "dot-gitignore" ? ".gitignore" : relative, FakeSecrets.Fill(File.ReadAllText(file)));
        }
    }

    private void Write(string relativePath, string content)
    {
        var path = Path.Combine(root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }
}
