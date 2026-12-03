using Lydius.Core.Dependencies;

namespace Lydius.Analyzers.Sca;

/// <summary>
/// Who depends on whom in one lockfile. Nodes are installs (an npm package can be installed in several
/// places, a NuGet package once per target framework); roots are what the project references directly:
/// direct dependencies, and local projects or workspace members. Built by the lockfile parsers.
/// </summary>
public sealed class DependencyGraph
{
    private readonly List<Node> nodes = [];

    public static DependencyGraph Empty { get; } = new();

    public int Count => nodes.Count;

    /// <returns>The new node's id.</returns>
    public int AddNode(Ecosystem ecosystem, string name, string? version, bool isRoot)
    {
        nodes.Add(new Node(new PackageRef(name, version), ecosystem.NormalizePackageName(name), isRoot));
        return nodes.Count - 1;
    }

    public void MarkRoot(int node) => nodes[node].IsRoot = true;

    public void AddEdge(int parent, int child)
    {
        if (parent != child)
        {
            nodes[parent].Children.Add(child);
        }
    }

    /// <summary>
    /// How the given package versions get into the project: the shortest path from each root that leads
    /// to one of them, shortest first, as root-to-package lists without repeats.
    /// </summary>
    /// <param name="name">Package name, compared normalized.</param>
    /// <param name="versions">Installed versions of it (usually one).</param>
    public IReadOnlyList<IReadOnlyList<PackageRef>> FindPaths(
        Ecosystem ecosystem, string name, IEnumerable<string> versions, int max = PackageRef.MaxPathsPerFinding)
    {
        var normalized = ecosystem.NormalizePackageName(name);
        var versionSet = versions.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var targets = Enumerable.Range(0, nodes.Count)
            .Where(i => nodes[i].NormalizedName == normalized && nodes[i].Package.Version is { } v && versionSet.Contains(v))
            .ToList();
        if (targets.Count == 0 || max <= 0)
        {
            return [];
        }

        var parents = new List<int>[nodes.Count];
        for (var i = 0; i < nodes.Count; i++)
        {
            foreach (var child in nodes[i].Children)
            {
                (parents[child] ??= []).Add(i);
            }
        }

        // Breadth-first from the vulnerable installs towards the roots: next[i] is the step from node i
        // towards the closest vulnerable install, so following it from a root gives its shortest path.
        var next = new int[nodes.Count];
        var distance = new int[nodes.Count];
        Array.Fill(distance, -1);
        var queue = new Queue<int>();
        foreach (var target in targets)
        {
            distance[target] = 0;
            next[target] = -1;
            queue.Enqueue(target);
        }

        while (queue.TryDequeue(out var current))
        {
            foreach (var parent in parents[current] ?? [])
            {
                if (distance[parent] < 0)
                {
                    distance[parent] = distance[current] + 1;
                    next[parent] = current;
                    queue.Enqueue(parent);
                }
            }
        }

        var hasRoots = nodes.Any(n => n.IsRoot);
        var starts = Enumerable.Range(0, nodes.Count)
            .Where(i => distance[i] >= 0 && (hasRoots ? nodes[i].IsRoot : parents[i] is null))
            .OrderBy(i => distance[i])
            .ThenBy(i => nodes[i].Package.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(i => i);

        var paths = new List<IReadOnlyList<PackageRef>>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var start in starts)
        {
            if (distance[start] >= PackageRef.MaxPathLength)
            {
                continue;
            }

            var path = new List<PackageRef>();
            for (var i = start; i >= 0; i = next[i])
            {
                path.Add(nodes[i].Package);
            }

            if (seen.Add(string.Join('\n', path)))
            {
                paths.Add(path);
                if (paths.Count == max)
                {
                    break;
                }
            }
        }

        return paths;
    }

    private sealed class Node(PackageRef package, string normalizedName, bool isRoot)
    {
        public PackageRef Package { get; } = package;

        public string NormalizedName { get; } = normalizedName;

        public bool IsRoot { get; set; } = isRoot;

        public HashSet<int> Children { get; } = [];
    }
}
