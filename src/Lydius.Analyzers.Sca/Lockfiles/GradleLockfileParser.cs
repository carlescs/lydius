using System.Text.RegularExpressions;
using Lydius.Core.Dependencies;

namespace Lydius.Analyzers.Sca.Lockfiles;

/// <summary>
/// Reads Gradle's dependency lock state, <c>gradle.lockfile</c> (<c>gradle dependencies --write-locks</c>): one
/// <c>group:artifact:version=configurations</c> line per resolved module, direct and transitive. The lockfile does not
/// say which are direct, so the modules named in the build script next to it (<c>build.gradle</c> or
/// <c>build.gradle.kts</c>, as <c>"group:artifact"</c> strings) are; without a build script every module counts as
/// direct. There are no links between modules: dependency paths are not shown.
/// </summary>
public static partial class GradleLockfileParser
{
    public const string FileName = "gradle.lockfile";

    public static IReadOnlyList<string> BuildScripts { get; } = ["build.gradle", "build.gradle.kts"];

    /// <param name="buildScript">The build script next to the lockfile, when there is one.</param>
    public static ParsedLockfile Read(string text, string manifestPath, string? buildScript = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        var declared = buildScript is null
            ? null
            : Declared().Matches(buildScript).Select(m => $"{m.Groups["group"].Value}:{m.Groups["artifact"].Value}").ToHashSet(StringComparer.OrdinalIgnoreCase);

        var graph = new DependencyGraph();
        var dependencies = new List<Dependency>();
        var seen = new HashSet<(string, string)>();
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#') || line.StartsWith("empty=", StringComparison.Ordinal))
            {
                continue;
            }

            var module = line.Split('=')[0];
            var parts = module.Split(':');
            if (parts.Length != 3 || parts.Any(string.IsNullOrWhiteSpace))
            {
                throw new LockfileFormatException($"{manifestPath} is not a Gradle lockfile: '{line}' is not group:artifact:version.");
            }

            var name = $"{parts[0]}:{parts[1]}";
            if (!seen.Add((name, parts[2])))
            {
                continue;
            }

            var isDirect = declared is null || declared.Contains(name);
            graph.AddNode(Ecosystem.Maven, name, parts[2], isDirect);
            dependencies.Add(new Dependency(Ecosystem.Maven, name, parts[2], isDirect, manifestPath));
        }

        return new ParsedLockfile(graph.Link([.. dependencies.OrderBy(d => d.Name, StringComparer.Ordinal).ThenBy(d => d.Version, StringComparer.Ordinal)]), graph);
    }

    [GeneratedRegex(@"[""'](?<group>[\w.\-]+):(?<artifact>[\w.\-]+)(?::[^""'\s]*)?[""']")]
    private static partial Regex Declared();
}
