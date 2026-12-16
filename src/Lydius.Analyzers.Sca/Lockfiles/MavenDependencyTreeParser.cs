using Lydius.Core.Dependencies;

namespace Lydius.Analyzers.Sca.Lockfiles;

/// <summary>
/// Reads the text output of <c>mvn dependency:tree -DoutputFile=dependency-tree.txt</c>: every resolved dependency,
/// direct and transitive, with who brings it in. Maven has no lockfile, so this is how a build tells Lydius what it
/// resolved (ADR 0073). Lines look like
/// <code>
/// com.example:app:jar:1.0.0
/// +- org.springframework:spring-core:jar:5.3.0:compile
/// |  \- org.springframework:spring-jcl:jar:5.3.0:compile
/// \- junit:junit:jar:4.12:test
/// </code>
/// A file can hold several modules' trees (each starts at a line without a prefix); <c>[INFO]</c> prefixes from a
/// captured log and verbose notes (<c>(version managed from …)</c>, <c>omitted for duplicate</c>) are ignored.
/// </summary>
public static class MavenDependencyTreeParser
{
    public const string FileName = "dependency-tree.txt";

    public static ParsedLockfile Read(string text, string manifestPath)
    {
        ArgumentNullException.ThrowIfNull(text);
        var tree = new Tree(manifestPath);
        foreach (var raw in text.Split('\n'))
        {
            var line = WithoutLogPrefix(raw.TrimEnd('\r'));
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var depth = Depth(line, out var coordinates);
            if (depth >= 0 && Parse(coordinates, isModule: depth == 0) is var (name, version))
            {
                tree.Add(depth, name, version);
            }
        }

        return tree.ToLockfile();
    }

    private static string WithoutLogPrefix(string line) =>
        line.StartsWith("[INFO]", StringComparison.Ordinal) ? line[6..].TrimStart(' ') : line;

    /// <summary>The graph built line by line: the node at each depth of the current path, and each package's directness.</summary>
    private sealed class Tree(string manifestPath)
    {
        private readonly DependencyGraph graph = new();
        private readonly Dictionary<(string Name, string Version), bool> packages = [];
        private readonly Dictionary<(string Name, string Version), int> nodes = [];
        private readonly List<int> parents = []; // -1 for the module itself
        private bool sawRoot;

        public void Add(int depth, string name, string version)
        {
            if (depth == 0)
            {
                sawRoot = true;
                parents.Clear();
                parents.Add(-1);
                return;
            }

            if (!sawRoot || depth > parents.Count)
            {
                throw new LockfileFormatException($"{manifestPath} is not the output of mvn dependency:tree.");
            }

            var node = Node((name, version), isDirect: depth == 1);
            parents.RemoveRange(depth, parents.Count - depth);
            if (parents[depth - 1] >= 0)
            {
                graph.AddEdge(parents[depth - 1], node);
            }

            parents.Add(node);
        }

        private int Node((string Name, string Version) key, bool isDirect)
        {
            packages[key] = isDirect || (packages.TryGetValue(key, out var direct) && direct);
            if (!nodes.TryGetValue(key, out var node))
            {
                nodes[key] = node = graph.AddNode(Ecosystem.Maven, key.Name, key.Version, isDirect);
            }
            else if (isDirect)
            {
                graph.MarkRoot(node);
            }

            return node;
        }

        public ParsedLockfile ToLockfile()
        {
            if (!sawRoot)
            {
                throw new LockfileFormatException($"{manifestPath} holds no dependency tree.");
            }

            IReadOnlyList<Dependency> dependencies = [.. packages
                .Select(p => new Dependency(Ecosystem.Maven, p.Key.Name, p.Key.Version, p.Value, manifestPath))
                .OrderBy(d => d.Name, StringComparer.Ordinal)
                .ThenBy(d => d.Version, StringComparer.Ordinal)];
            return new ParsedLockfile(graph.Link(dependencies), graph);
        }
    }

    /// <summary>How deep the line is (0 for the module), from its tree prefix; -1 when it is not a tree line.</summary>
    private static int Depth(string line, out string coordinates)
    {
        var i = 0;
        while (i < line.Length && line[i] is '|' or '+' or '\\' or '-' or ' ')
        {
            i++;
        }

        coordinates = line[i..];
        if (i % 3 != 0 || coordinates.Length == 0)
        {
            return -1;
        }

        return i / 3;
    }

    /// <summary>
    /// <c>groupId:artifactId:type[:classifier]:version[:scope]</c> to (<c>groupId:artifactId</c>, version); the module's
    /// own line has no scope.
    /// </summary>
    private static (string Name, string Version)? Parse(string coordinates, bool isModule)
    {
        var end = coordinates.IndexOf(' ', StringComparison.Ordinal);
        var parts = (end < 0 ? coordinates : coordinates[..end]).Split(':');
        var minimum = isModule ? 4 : 5;
        if (parts.Length < minimum || parts.Length > minimum + 1 || parts.Any(string.IsNullOrWhiteSpace))
        {
            return null;
        }

        var version = isModule ? parts[^1] : parts[^2];
        return ($"{parts[0]}:{parts[1]}", version);
    }
}
