using System.CommandLine;
using System.Net;
using Lydius.Cli.Server;
using Lydius.Core.Contracts;
using Lydius.Core.Dependencies;
using Lydius.Core.Findings;
using Lydius.Core.Rules;
using Lydius.Testing;

namespace Lydius.Cli.Tests;

public sealed class ScanCommandTests
{
    private const string Server = "https://lydius.test";
    private static readonly string NuGetApp = TestPaths.Fixture("sca", "nuget-app");

    private readonly FakeLydiusServer server = new();

    [Fact]
    public async Task Uploads_findings_and_dependencies_and_passes_on_the_first_analysis()
    {
        var (exitCode, output, _) = await RunAsync(Scan(NuGetApp, "--branch", "main", "--commit", "abc1234def"));

        Assert.Equal(ExitCodes.Success, exitCode);
        var upload = Assert.Single(server.Uploads);
        Assert.Equal(("main", "abc1234def"), (upload.Branch, upload.CommitSha));
        Assert.Equal(["GHSA-ghhp-997w-qr28", "GHSA-5crp-9r3c-p9vr"], upload.Findings.Select(f => f.RuleId));
        Assert.Equal(4, upload.Dependencies.Count);
        Assert.Equal(
            [[new PackageRef("Microsoft.Extensions.Logging", "8.0.0"), new PackageRef("System.Text.Encodings.Web", "4.5.0")]],
            upload.Findings[0].DependencyPaths);
        Assert.Equal((new Uri(Server), "lyd_test"), Assert.Single(server.Connections));
        Assert.Contains("Scanning", output, StringComparison.Ordinal);
        Assert.Contains("(main @ abc1234)", output, StringComparison.Ordinal);
        Assert.Contains("No baseline yet: this analysis is the baseline.", output, StringComparison.Ordinal);
        Assert.Contains("Quality gate: PASSED", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Fails_with_the_servers_gate_and_marks_new_findings()
    {
        server.BaselineFingerprints = [];

        var (exitCode, output, _) = await RunAsync(Scan(NuGetApp, "--branch", "main", "--commit", "abc1234"));

        Assert.Equal(ExitCodes.GateFailed, exitCode);
        Assert.Contains("NEW  CRITICAL  GHSA-ghhp-997w-qr28  packages.lock.json", output, StringComparison.Ordinal);
        Assert.Contains("NEW  HIGH      GHSA-5crp-9r3c-p9vr  packages.lock.json", output, StringComparison.Ordinal);
        Assert.Contains("via: Microsoft.Extensions.Logging@8.0.0 > System.Text.Encodings.Web@4.5.0", output, StringComparison.Ordinal);
        Assert.Contains("via: Newtonsoft.Json@12.0.3 (direct dependency)", output, StringComparison.Ordinal);
        Assert.Contains("via: Fixture.Shared > Newtonsoft.Json@12.0.3", output, StringComparison.Ordinal);
        Assert.Contains("Compared with main @ 0123456: 2 new, 0 existing, 0 fixed.", output, StringComparison.Ordinal);
        Assert.Contains("Quality gate: FAILED - 2 new critical or high issue(s).", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Known_findings_do_not_fail_the_gate()
    {
        var (_, _, _) = await RunAsync(Scan(NuGetApp, "--branch", "main", "--commit", "abc1234"));
        server.BaselineFingerprints = [.. server.Uploads[0].Findings.Select(f => f.Fingerprint)];

        var (exitCode, output, _) = await RunAsync(Scan(NuGetApp, "--branch", "main", "--commit", "def5678"));

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.DoesNotContain("NEW ", output, StringComparison.Ordinal);
        Assert.Contains("0 new, 2 existing, 0 fixed.", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Uploads_secret_findings_without_the_secret()
    {
        using var repo = await GitRepository.CreateAsync("main");
        var token = FakeSecrets.Get("github-token");
        await File.WriteAllTextAsync(Path.Combine(repo.Path, "deploy.sh"), $"#!/bin/sh\nexport GITHUB_TOKEN={token}\n", TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(repo.Path, ".gitignore"), "*.local\n", TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(repo.Path, "dev.local"), token, TestContext.Current.CancellationToken);
        server.BaselineFingerprints = [];

        var (exitCode, output, _) = await RunAsync(Scan(repo.Path));

        Assert.Equal(ExitCodes.GateFailed, exitCode);
        var finding = Assert.Single(server.Uploads.Single().Findings);
        Assert.Equal((FindingKind.Secret, "secret/github-token", "deploy.sh", 2), (finding.Kind, finding.RuleId, finding.FilePath, finding.Line));
        Assert.Contains("NEW  CRITICAL  secret/github-token  deploy.sh:2", output, StringComparison.Ordinal);
        Assert.Contains("Checked 3 file(s) for secrets.", output, StringComparison.Ordinal);
        Assert.DoesNotContain(token, output, StringComparison.Ordinal);
        Assert.DoesNotContain(token, finding.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Uploads_csharp_findings_and_reports_a_leaked_secret_once()
    {
        using var repo = await GitRepository.CreateAsync("main");
        var key = FakeSecrets.Get("stripe-secret-key");
        await File.WriteAllTextAsync(
            Path.Combine(repo.Path, "Billing.cs"),
            $$"""
            namespace App; class Billing
            {
                public const string Password = "{{key}}";
                public const string AdminPassword = "hunter2";
                public byte[] Hash(byte[] b) => System.Security.Cryptography.MD5.HashData(b);
            }
            """,
            TestContext.Current.CancellationToken);

        var (exitCode, output, _) = await RunAsync(Scan(repo.Path));

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Equal(
            [("secret/stripe-secret-key", 3), ("csharp/hardcoded-credential", 4), ("csharp/weak-hash", 5)],
            server.Uploads.Single().Findings.Select(f => (f.RuleId, f.Line ?? 0)));
        Assert.Contains("Analyzed 1 C# file(s), without project information.", output, StringComparison.Ordinal);
        Assert.DoesNotContain(key, output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Uploads_typescript_findings_masked_and_reports_a_leaked_secret_once()
    {
        using var repo = await GitRepository.CreateAsync("main");
        var key = FakeSecrets.Get("stripe-secret-key");
        var weak = "hunt" + "er2";
        await File.WriteAllTextAsync(
            Path.Combine(repo.Path, "billing.ts"),
            $$"""
            import { exec } from 'child_process';
            export const stripe = { password: '{{key}}' };
            export const admin = { password: '{{weak}}' };
            export function backup(dir: string) { exec('tar -czf backup.tgz ' + dir); }
            """,
            TestContext.Current.CancellationToken);

        var (exitCode, output, _) = await RunAsync(Scan(repo.Path));

        Assert.Equal(ExitCodes.Success, exitCode);
        var findings = server.Uploads.Single().Findings;
        Assert.Equal(
            [("secret/stripe-secret-key", 2), ("typescript/hardcoded-credential", 3), ("typescript/command-injection", 4)],
            findings.Select(f => (f.RuleId, f.Line ?? 0)));
        Assert.Contains("Analyzed 1 TypeScript/JavaScript file(s).", output, StringComparison.Ordinal);
        Assert.All(findings, f => Assert.DoesNotContain(key, f.Snippet!.Text, StringComparison.Ordinal));
        Assert.All(findings, f => Assert.DoesNotContain(weak, f.Snippet!.Text, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Uploads_go_findings_masked_and_reports_a_leaked_secret_once()
    {
        using var repo = await GitRepository.CreateAsync("main");
        var key = FakeSecrets.Get("stripe-secret-key");
        var weak = "hunt" + "er2";
        await File.WriteAllTextAsync(
            Path.Combine(repo.Path, "billing.go"),
            $$"""
            package billing

            import "os/exec"

            const stripePassword = "{{key}}"
            const adminPassword = "{{weak}}"

            func backup(dir string) error { return exec.Command("sh", "-c", "tar -czf backup.tgz "+dir).Run() }
            """,
            TestContext.Current.CancellationToken);

        var (exitCode, output, _) = await RunAsync(Scan(repo.Path));

        Assert.Equal(ExitCodes.Success, exitCode);
        var findings = server.Uploads.Single().Findings;
        Assert.Equal(
            [("secret/stripe-secret-key", 5), ("go/hardcoded-credential", 6), ("go/command-injection", 8)],
            findings.Select(f => (f.RuleId, f.Line ?? 0)));
        Assert.Contains("Analyzed 1 Go file(s).", output, StringComparison.Ordinal);
        Assert.All(findings, f => Assert.DoesNotContain(key, f.Snippet!.Text, StringComparison.Ordinal));
        Assert.All(findings, f => Assert.DoesNotContain(weak, f.Snippet!.Text, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Uploads_html_and_css_findings()
    {
        using var repo = await GitRepository.CreateAsync("main");
        await File.WriteAllTextAsync(
            Path.Combine(repo.Path, "index.html"),
            """
            <!DOCTYPE html>
            <html lang="en"><title>App</title>
            <script src="http://cdn.example.com/app.js"></script>
            <img src="logo.png">
            </html>
            """,
            TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(repo.Path, "site.css"), "body { margin: 0; }\n.unused {}\n", TestContext.Current.CancellationToken);

        var (exitCode, output, _) = await RunAsync(Scan(repo.Path));

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Equal(
            [("html/cleartext-url", 3), ("html/missing-integrity", 3), ("html/missing-alt", 4), ("css/empty-rule", 2)],
            server.Uploads.Single().Findings
                .Select(f => (f.RuleId, f.Line ?? 0))
                .OrderBy(f => f.RuleId.StartsWith("css/", StringComparison.Ordinal)).ThenBy(f => f.Item2).ThenBy(f => f.RuleId, StringComparer.Ordinal));
        Assert.Contains("Analyzed 1 HTML and 1 CSS file(s).", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Leaves_out_the_rules_the_project_turned_off()
    {
        using var repo = await GitRepository.CreateAsync("main");
        await File.WriteAllTextAsync(
            Path.Combine(repo.Path, "Billing.cs"),
            """
            namespace App; class Billing
            {
                public const string AdminPassword = "hunter2";
                public byte[] Hash(byte[] b) => System.Security.Cryptography.MD5.HashData(b);
            }
            """,
            TestContext.Current.CancellationToken);
        server.DisabledRules.Add("csharp/weak-hash");

        var (exitCode, output, _) = await RunAsync(Scan(repo.Path));

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Equal(["csharp/hardcoded-credential"], server.Uploads.Single().Findings.Select(f => f.RuleId));
        Assert.Contains($"Rules turned off for this project: csharp/weak-hash{Environment.NewLine}", output, StringComparison.Ordinal);
        Assert.Matches(@"Optional rules not turned on for this project: \d+", output);
        Assert.DoesNotContain("MD5", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Leaves_out_the_paths_the_project_excluded()
    {
        using var repo = await GitRepository.CreateAsync("main");
        const string Code = """
            namespace App; class Billing
            {
                public byte[] Hash(byte[] b) => System.Security.Cryptography.MD5.HashData(b);
            }
            """;
        foreach (var path in (string[])["src/Billing.cs", "samples/Demo/Billing.cs", "src/Billing.Designer.cs", "vendor/Billing.cs"])
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(repo.Path, path))!);
            await File.WriteAllTextAsync(Path.Combine(repo.Path, path), Code, TestContext.Current.CancellationToken);
        }

        server.AnalysisExclusions.AddRange(["samples/", "*.Designer.cs"]);

        var (exitCode, output, _) = await RunAsync(Scan(repo.Path, "--exclude", "vendor/**"));

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Equal(["src/Billing.cs"], server.Uploads.Single().Findings.Select(f => f.FilePath));
        Assert.Contains("Paths excluded from analysis for this project: samples/, *.Designer.cs", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_server_without_exclusions_excludes_nothing()
    {
        var handler = new FakeHttpHandler();
        var client = new LydiusApiClient(new HttpClient(handler) { BaseAddress = new Uri(Server + "/") });

        var rules = await client.GetProjectRulesAsync(TestContext.Current.CancellationToken);

        Assert.Empty(rules.AnalysisExclusions!);
        Assert.Empty(rules.CoverageExclusions!);
    }

    [Fact]
    public async Task Gives_findings_the_severities_the_server_set_for_their_rules()
    {
        using var repo = await GitRepository.CreateAsync("main");
        await File.WriteAllTextAsync(
            Path.Combine(repo.Path, "Billing.cs"),
            """
            namespace App; class Billing
            {
                public byte[] Hash(byte[] b) => System.Security.Cryptography.MD5.HashData(b);
            }
            """,
            TestContext.Current.CancellationToken);
        server.SeverityOverrides["csharp/weak-hash"] = Severity.Critical;

        var (exitCode, output, _) = await RunAsync(Scan(repo.Path));

        Assert.Equal(ExitCodes.Success, exitCode);
        var finding = Assert.Single(server.Uploads.Single().Findings);
        Assert.Equal(("csharp/weak-hash", Severity.Critical), (finding.RuleId, finding.Severity));
        Assert.NotNull(finding.Snippet); // snippets are collected for the findings as uploaded
        Assert.Contains("Rule severities changed on the server: csharp/weak-hash → Critical", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_server_without_rule_selection_turns_no_rule_off()
    {
        var handler = new FakeHttpHandler();
        var client = new LydiusApiClient(new HttpClient(handler) { BaseAddress = new Uri(Server + "/") });

        var rules = await client.GetProjectRulesAsync(TestContext.Current.CancellationToken);

        Assert.Empty(rules.DisabledRules);
        Assert.Null(rules.RuleSettings);
        Assert.Equal(["/api/project/rules"], handler.Requests);
    }

    [Fact]
    public async Task Reports_methods_above_the_projects_complexity_maximum()
    {
        using var repo = await GitRepository.CreateAsync("main");
        await File.WriteAllTextAsync(
            Path.Combine(repo.Path, "Router.cs"),
            """
            namespace App; class Router
            {
                public int Route(int a, int b)
                {
                    if (a > 0 && b > 0) { return 1; }
                    return a > b ? 2 : 3;
                }
            }
            """,
            TestContext.Current.CancellationToken);
        server.MaxCyclomaticComplexity = 3;

        await RunAsync(Scan(repo.Path));

        var finding = Assert.Single(server.Uploads.Single().Findings);
        Assert.Equal("csharp/cyclomatic-complexity", finding.RuleId);
        Assert.Contains("cyclomatic complexity of 4, above the maximum of 3", finding.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Uses_the_projects_cognitive_complexity_maximum()
    {
        using var repo = await GitRepository.CreateAsync("main");
        await File.WriteAllTextAsync(
            Path.Combine(repo.Path, "Router.cs"),
            """
            namespace App; class Router
            {
                public int Route(int a, bool b)
                {
                    if (a > 0)
                    {
                        if (b)
                        {
                            for (var i = 0; i < a; i++)
                            {
                                a -= i;
                            }
                        }
                    }
                    return 0;
                }
            }
            """,
            TestContext.Current.CancellationToken);
        server.MaxCognitiveComplexity = 5;

        await RunAsync(Scan(repo.Path));

        var finding = Assert.Single(server.Uploads.Single().Findings, f => f.RuleId == "csharp/cognitive-complexity");
        Assert.Equal("csharp/cognitive-complexity", finding.RuleId);
        Assert.Contains("cognitive complexity of 6, above the maximum of 5", finding.Message, StringComparison.Ordinal);
        Assert.NotNull(finding.Complexity);
        Assert.Equal((6, 5, 0, "Cognitive"), (finding.Complexity.Complexity, finding.Complexity.Maximum, finding.Complexity.Base, finding.Complexity.Calculation));
        Assert.Equal([1, 2, 3], finding.Complexity.Points.Select(p => p.Weight));
    }

    [Fact]
    public async Task Allows_methods_up_to_the_projects_complexity_maximum()
    {
        using var repo = await GitRepository.CreateAsync("main");
        await File.WriteAllTextAsync(
            Path.Combine(repo.Path, "Router.cs"),
            "namespace App; class Router { public int Route(int a, int b) { if (a > 0 && b > 0) { return 1; } return a > b ? 2 : 3; } }",
            TestContext.Current.CancellationToken);
        server.MaxCyclomaticComplexity = 4;

        await RunAsync(Scan(repo.Path));

        Assert.Empty(server.Uploads.Single().Findings);
    }

    [Fact]
    public async Task Leaves_out_complexity_findings_when_the_project_turned_the_rules_off()
    {
        using var repo = await GitRepository.CreateAsync("main");
        await File.WriteAllTextAsync(
            Path.Combine(repo.Path, "Router.cs"),
            "namespace App; class Router { public int Route(int a, int b) { if (a > 0 && b > 0) { return 1; } return a > b ? 2 : 3; } }",
            TestContext.Current.CancellationToken);
        server.MaxCyclomaticComplexity = 1;
        server.MaxCognitiveComplexity = 1;
        server.DisabledRules.AddRange(["csharp/cyclomatic-complexity", "csharp/cognitive-complexity"]);

        await RunAsync(Scan(repo.Path));

        Assert.Empty(server.Uploads.Single().Findings);
    }

    [Fact]
    public async Task Uploads_the_code_around_findings_with_secrets_masked()
    {
        using var repo = await GitRepository.CreateAsync("main");
        var key = FakeSecrets.Get("stripe-secret-key");
        // Too short for the secret rules: only the credential finding on its line masks it, in every snippet.
        var weak = "hunt" + "er2";
        var body = string.Concat(Enumerable.Range(1, 10).Select(i => $"    public int F{i}() => {i};\n"));
        await File.WriteAllTextAsync(
            Path.Combine(repo.Path, "Billing.cs"),
            "namespace App; class Billing\n{\n" + body
                + $"    public const string Password = \"{key}\";\n"
                + $"    public const string AdminPassword = \"{weak}\";\n"
                + "    public byte[] Hash(byte[] b) => System.Security.Cryptography.MD5.HashData(b);\n}\n",
            TestContext.Current.CancellationToken);

        await RunAsync(Scan(repo.Path));

        var findings = server.Uploads.Single().Findings;
        Assert.Equal(["secret/stripe-secret-key", "csharp/hardcoded-credential", "csharp/weak-hash"], findings.Select(f => f.RuleId));
        Assert.All(findings, f => Assert.NotNull(f.Snippet));
        Assert.All(findings, f => Assert.DoesNotContain(key, f.Snippet!.Text, StringComparison.Ordinal));
        Assert.All(findings, f => Assert.DoesNotContain(weak, f.Snippet!.Text, StringComparison.Ordinal));

        // Four lines of context before the weak hash (line 15); the file ends a line after it.
        var hash = findings[2];
        Assert.Equal((15, 11), (hash.Line, hash.Snippet!.StartLine));
        var lines = hash.Snippet.Text.Split('\n');
        Assert.Equal(6, lines.Length);
        Assert.Equal("    public int F9() => 9;", lines[0]);
        Assert.Equal("    public const string AdminPassword = \"*******\";", lines[3]);
        Assert.Equal("}", lines[^1]);
    }

    [Fact]
    public async Task No_snippets_uploads_no_code()
    {
        using var repo = await GitRepository.CreateAsync("main");
        await File.WriteAllTextAsync(
            Path.Combine(repo.Path, "Hashing.cs"),
            "namespace App; class Hashing { public byte[] Hash(byte[] b) => System.Security.Cryptography.MD5.HashData(b); }",
            TestContext.Current.CancellationToken);

        await RunAsync(Scan(repo.Path, "--no-snippets"));

        var finding = Assert.Single(server.Uploads.Single().Findings);
        Assert.Equal((1, null), (finding.Line, finding.Snippet));
    }

    [Fact]
    public async Task Uploads_the_code_that_fixed_the_baselines_findings()
    {
        using var repo = await GitRepository.CreateAsync("main");
        await File.WriteAllTextAsync(
            Path.Combine(repo.Path, "Hashing.cs"),
            "class Hashing\n{\n    public byte[] Hash(byte[] b) => System.Security.Cryptography.SHA256.HashData(b);\n}\n",
            TestContext.Current.CancellationToken);
        server.FixedCode.Add(new FixedFindingCode(
            42, "csharp/weak-hash", "Hashing.cs", 3, null,
            new CodeSnippet(1, "class Hashing\n{\n    public byte[] Hash(byte[] b) => System.Security.Cryptography.MD5.HashData(b);\n}")));
        server.FixedCode.Add(new FixedFindingCode(43, "csharp/weak-hash", "Deleted.cs", 1, null, new CodeSnippet(1, "class Deleted { }")));

        var (exitCode, output, _) = await RunAsync(Scan(repo.Path));

        Assert.Equal(ExitCodes.Success, exitCode);
        var (_, request) = Assert.Single(server.FixUploads);
        Assert.Equal([42L, 43L], request.Fixes.Select(f => f.FindingId).Order());
        var fix = request.Fixes.Single(f => f.FindingId == 42);
        Assert.Equal(1, fix.Snippet!.StartLine);
        Assert.Contains("SHA256.HashData", fix.Snippet.Text, StringComparison.Ordinal);
        Assert.True(request.Fixes.Single(f => f.FindingId == 43).FileRemoved);
        Assert.Contains("Uploaded the code that fixed 2 issue(s).", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task No_snippets_uploads_no_fix_code()
    {
        using var repo = await GitRepository.CreateAsync("main");
        server.FixedCode.Add(new FixedFindingCode(43, "csharp/weak-hash", "Deleted.cs", 1, null, new CodeSnippet(1, "class Deleted { }")));

        await RunAsync(Scan(repo.Path, "--no-snippets"));

        Assert.Empty(server.FixUploads);
    }

    [Fact]
    public async Task A_failed_fix_upload_is_a_warning()
    {
        using var repo = await GitRepository.CreateAsync("main");
        server.FixedCode.Add(new FixedFindingCode(43, "csharp/weak-hash", "Deleted.cs", 1, null, new CodeSnippet(1, "class Deleted { }")));
        server.FixUploadError = new LydiusServerException("The Lydius server answered 500 Internal Server Error.");

        var (exitCode, _, error) = await RunAsync(Scan(repo.Path));

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Contains("warning: could not upload the code that fixed issues", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Csharp_problems_are_warnings()
    {
        using var repo = await GitRepository.CreateAsync("main");
        await File.WriteAllTextAsync(Path.Combine(repo.Path, "A.cs"), "namespace App; class A { }", TestContext.Current.CancellationToken);

        var (exitCode, _, error) = await RunAsync(Scan(repo.Path, "--solution", "missing.slnx"));

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Contains("warning: --solution missing.slnx: file not found", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Server_and_token_can_come_from_the_environment()
    {
        var variables = new Dictionary<string, string> { ["LYDIUS_SERVER_URL"] = "https://ci.example/lydius", ["LYDIUS_TOKEN"] = "lyd_env" };

        var (exitCode, _, _) = await RunAsync(["scan", "--path", NuGetApp, "--branch", "main", "--commit", "abc1234"], variables);

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Equal((new Uri("https://ci.example/lydius"), "lyd_env"), Assert.Single(server.Connections));
    }

    [Fact]
    public async Task A_server_is_required()
    {
        var (exitCode, _, error) = await RunAsync(["scan", "--path", NuGetApp, "--token", "t", "--branch", "main", "--commit", "abc1234"]);

        Assert.Equal(ExitCodes.Error, exitCode);
        Assert.Contains("no Lydius server configured", error, StringComparison.Ordinal);
        Assert.Empty(server.Connections);
    }

    [Fact]
    public async Task A_token_is_required()
    {
        var (exitCode, _, error) = await RunAsync(["scan", "--path", NuGetApp, "--server", Server, "--branch", "main", "--commit", "abc1234"]);

        Assert.Equal(ExitCodes.Error, exitCode);
        Assert.Contains("no project token", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("GITHUB_HEAD_REF", "feature/pr", "GITHUB_REF_NAME", "123/merge", "feature/pr")]
    [InlineData("GITHUB_HEAD_REF", "", "GITHUB_REF_NAME", "main", "main")]
    [InlineData("LYDIUS_BRANCH", "release", "GITHUB_HEAD_REF", "feature/pr", "release")]
    public async Task Branch_and_commit_come_from_ci_variables(string name1, string value1, string name2, string value2, string expected)
    {
        var variables = new Dictionary<string, string> { [name1] = value1, [name2] = value2, ["GITHUB_SHA"] = "0123456789abcdef0123456789abcdef01234567" };

        var (exitCode, _, _) = await RunAsync(["scan", "--path", NuGetApp, "--server", Server, "--token", "t"], variables);

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Equal((expected, "0123456789abcdef0123456789abcdef01234567"), (server.Uploads[0].Branch, server.Uploads[0].CommitSha));
    }

    public static TheoryData<Dictionary<string, string>, string, string?, string?> MergeRequestVariables() => new()
    {
        { new() { ["CI_MERGE_REQUEST_IID"] = "12", ["CI_MERGE_REQUEST_SOURCE_BRANCH_NAME"] = "feature/x", ["CI_MERGE_REQUEST_TARGET_BRANCH_NAME"] = "develop" }, "feature/x", "12", "develop" },
        { new() { ["SYSTEM_PULLREQUEST_PULLREQUESTNUMBER"] = "5", ["SYSTEM_PULLREQUEST_SOURCEBRANCH"] = "refs/heads/feature/y", ["SYSTEM_PULLREQUEST_TARGETBRANCH"] = "refs/heads/main" }, "feature/y", "5", "main" },
        { new() { ["LYDIUS_MERGE_REQUEST"] = "9", ["LYDIUS_TARGET_BRANCH"] = "trunk", ["LYDIUS_BRANCH"] = "topic" }, "topic", "9", "trunk" },
        { new() { ["CI_MERGE_REQUEST_IID"] = "3", ["CI_MERGE_REQUEST_SOURCE_BRANCH_NAME"] = "main", ["CI_MERGE_REQUEST_TARGET_BRANCH_NAME"] = "main" }, "main", null, null },
        { new() { ["CI_COMMIT_REF_NAME"] = "main" }, "main", null, null },
    };

    [Theory]
    [MemberData(nameof(MergeRequestVariables))]
    public async Task Merge_requests_come_from_ci_variables(Dictionary<string, string> variables, string branch, string? id, string? target)
    {
        variables["CI_COMMIT_SHA"] = "0123456789abcdef0123456789abcdef01234567";

        var (exitCode, _, _) = await RunAsync(["scan", "--path", NuGetApp, "--server", Server, "--token", "t"], variables);

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Equal(branch, server.Uploads[0].Branch);
        Assert.Equal(id is null ? null : new MergeRequestRef(id, target!), server.Uploads[0].MergeRequest);
    }

    [Fact]
    public async Task Merge_request_options_win_over_ci_variables()
    {
        var variables = new Dictionary<string, string>
        {
            ["CI_MERGE_REQUEST_IID"] = "12",
            ["CI_MERGE_REQUEST_TARGET_BRANCH_NAME"] = "develop",
            ["CI_MERGE_REQUEST_TITLE"] = "CI title",
            ["CI_PROJECT_URL"] = "https://gitlab.example/group/app",
        };

        var (exitCode, _, _) = await RunAsync(
            Scan(NuGetApp, "--branch", "feature/x", "--commit", "abc1234", "--merge-request", "77", "--target-branch", "release",
                "--merge-request-title", "Explicit title", "--merge-request-url", "https://example.com/pr/77"),
            variables);

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Equal(new MergeRequestRef("77", "release", "Explicit title", "https://example.com/pr/77"), server.Uploads[0].MergeRequest);
    }

    [Fact]
    public async Task Merge_request_title_and_url_come_from_lydius_environment_variables()
    {
        var variables = new Dictionary<string, string>
        {
            ["LYDIUS_BRANCH"] = "topic",
            ["LYDIUS_MERGE_REQUEST"] = "9",
            ["LYDIUS_TARGET_BRANCH"] = "trunk",
            ["LYDIUS_MERGE_REQUEST_TITLE"] = "Env PR title",
            ["LYDIUS_MERGE_REQUEST_URL"] = "https://git.example/org/repo/pull/9",
            ["CI_COMMIT_SHA"] = "0123456789abcdef0123456789abcdef01234567",
        };

        var (exitCode, _, _) = await RunAsync(["scan", "--path", NuGetApp, "--server", Server, "--token", "t"], variables);

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Equal(new MergeRequestRef("9", "trunk", "Env PR title", "https://git.example/org/repo/pull/9"), server.Uploads[0].MergeRequest);
    }

    [Theory]
    [InlineData("--merge-request", "7", "needs both its number")]
    [InlineData("--target-branch", "develop", "needs both its number")]
    [InlineData("--target-branch", "feature/x", "needs both its number")]
    [InlineData("--merge-request-title", "Some title", "a merge request title or URL needs --merge-request")]
    [InlineData("--merge-request-url", "https://example.com/pr/7", "a merge request title or URL needs --merge-request")]
    public async Task Half_a_merge_request_is_an_error(string option, string value, string expected)
    {
        var (exitCode, _, error) = await RunAsync(Scan(NuGetApp, "--branch", "feature/x", "--commit", "abc1234", option, value));

        Assert.Equal(ExitCodes.Error, exitCode);
        Assert.Contains(expected, error, StringComparison.Ordinal);
        Assert.Empty(server.Uploads);
    }

    [Fact]
    public async Task A_merge_request_into_the_scanned_branch_is_an_error()
    {
        var (exitCode, _, error) = await RunAsync(
            Scan(NuGetApp, "--branch", "main", "--commit", "abc1234", "--merge-request", "7", "--target-branch", "main"));

        Assert.Equal(ExitCodes.Error, exitCode);
        Assert.Contains("the merge request's target branch is the scanned branch (main)", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Branch_and_commit_fall_back_to_the_git_checkout()
    {
        using var repo = await GitRepository.CreateAsync("topic/git");

        var (exitCode, _, _) = await RunAsync(["scan", "--path", repo.Path, "--server", Server, "--token", "t"]);

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Equal(("topic/git", repo.HeadCommit), (server.Uploads[0].Branch, server.Uploads[0].CommitSha));
    }

    [Fact]
    public async Task A_detached_checkout_without_ci_variables_needs_an_explicit_branch()
    {
        using var repo = await GitRepository.CreateAsync("main");
        await repo.GitAsync("checkout", "--detach");

        var (exitCode, _, error) = await RunAsync(["scan", "--path", repo.Path, "--server", Server, "--token", "t"]);

        Assert.Equal(ExitCodes.Error, exitCode);
        Assert.Contains("could not determine the branch", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Missing_directory_is_an_error()
    {
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        var (exitCode, _, error) = await RunAsync(Scan(missing, "--branch", "main", "--commit", "abc1234"));

        Assert.Equal(ExitCodes.Error, exitCode);
        Assert.Contains("Directory not found", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Invalid_server_url_exits_with_error_code_not_gate_failure()
    {
        var (exitCode, _, error) = await RunAsync(["scan", "--server", "not a url"]);

        Assert.Equal(ExitCodes.Error, exitCode);
        Assert.Contains("--server must be an absolute http(s) URL", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unknown_arguments_exit_with_error_code_not_gate_failure()
    {
        var (exitCode, _, _) = await RunAsync(["scan", "--no-such-option"]);

        Assert.Equal(ExitCodes.Error, exitCode);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "rejected the project token")]
    [InlineData(HttpStatusCode.InternalServerError, "answered 500")]
    public async Task Server_errors_exit_with_error_code(HttpStatusCode status, string expected)
    {
        var handler = new FakeHttpHandler().Map("/api/advisories/query", () => new HttpResponseMessage(status));
        var client = new LydiusApiClient(new HttpClient(handler) { BaseAddress = new Uri(Server + "/") });
        var environment = new CliEnvironment(_ => null, (_, _) => client, _ => new FakeGitHub(), _ => new FakeGitLab(), _ => new FakeAzureDevOps());

        var (exitCode, _, error) = await RunAsync(Scan(NuGetApp, "--branch", "main", "--commit", "abc1234"), environment: environment);

        Assert.Equal(ExitCodes.Error, exitCode);
        Assert.Contains(expected, error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unreachable_server_exits_with_error_code()
    {
        // Nothing listens on the discard port, so the connection is refused.
        var environment = CliEnvironment.Default with { GetVariable = _ => null };

        var (exitCode, _, error) = await RunAsync(
            ["scan", "--path", NuGetApp, "--server", "http://127.0.0.1:9", "--token", "t", "--branch", "main", "--commit", "abc1234"], environment: environment);

        Assert.Equal(ExitCodes.Error, exitCode);
        Assert.Contains("Could not reach the Lydius server at http://127.0.0.1:9/", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Api_client_sends_the_token_and_the_expected_body()
    {
        HttpRequestMessage? sent = null;
        string? body = null;
        var handler = new FakeHttpHandler().Map("/base/api/advisories/query", () => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"matches":[]}""", System.Text.Encoding.UTF8, "application/json"),
        });
        var http = LydiusApiClient.CreateHttpClient(new Uri(Server + "/base"), "lyd_secret");
        using var capturing = new HttpClient(new CapturingHandler(handler, (request, content) => (sent, body) = (request, content)))
        {
            BaseAddress = http.BaseAddress,
        };
        capturing.DefaultRequestHeaders.Authorization = http.DefaultRequestHeaders.Authorization;

        await new LydiusApiClient(capturing).QueryAsync([new PackageVersion(Ecosystem.Npm, "lodash", "4.17.20")], TestContext.Current.CancellationToken);

        Assert.Equal("Bearer lyd_secret", sent!.Headers.Authorization!.ToString());
        Assert.Equal("""{"packages":[{"ecosystem":"npm","name":"lodash","version":"4.17.20"}]}""", body);
    }

    private static string[] Scan(string path, params string[] extra) =>
        ["scan", "--path", path, "--server", Server, "--token", "lyd_test", .. extra];

    private async Task<(int ExitCode, string Output, string Error)> RunAsync(
        string[] args, Dictionary<string, string>? variables = null, CliEnvironment? environment = null)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var configuration = new InvocationConfiguration { Output = output, Error = error };

        var exitCode = await LydiusCommandLine.InvokeAsync(
            args, configuration, environment ?? server.Environment(variables), TestContext.Current.CancellationToken);

        return (exitCode, output.ToString(), error.ToString());
    }

    private sealed class CapturingHandler(HttpMessageHandler inner, Action<HttpRequestMessage, string> capture) : DelegatingHandler(inner)
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            capture(request, await request.Content!.ReadAsStringAsync(cancellationToken));
            return await base.SendAsync(request, cancellationToken);
        }
    }
}
