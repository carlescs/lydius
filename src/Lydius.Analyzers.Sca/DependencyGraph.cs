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

        var parents = Parents();
        var (next, distance) = TowardsTargets(targets, parents);

        var hasRoots = nodes.Any(n => n.IsRoot);
        var starts = Enumerable.Range(0, nodes.Count)
            .Where(i => distance[i] >= 0 && (hasRoots ? nodes[i].IsRoot : parents[i] is null))
            .OrderBy(i => distance[i])
            .ThenBy(i => nodes[i].Package.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(i => i)
            .Where(i => distance[i] < PackageRef.MaxPathLength);

        var seen = new HashSet<string>(StringComparer.Ordinal);
        return [.. starts
            .Select(start => PathFrom(start, next))
            .Where(path => seen.Add(string.Join('\n', path)))
            .Take(max)];
    }

    /// <summary>The packages from <paramref name="start"/> to a target, following <paramref name="next"/>.</summary>
    private List<PackageRef> PathFrom(int start, int[] next)
    {
        var path = new List<PackageRef>();
        for (var i = start; i >= 0; i = next[i])
        {
            path.Add(nodes[i].Package);
        }

        return path;
    }

    /// <summary>The nodes that depend on each node; null for nodes nothing depends on.</summary>
    private List<int>?[] Parents()
    {
        var parents = new List<int>?[nodes.Count];
        for (var i = 0; i < nodes.Count; i++)
        {
            foreach (var child in nodes[i].Children)
            {
                (parents[child] ??= []).Add(i);
            }
        }

        return parents;
    }

    /// <summary>
    /// Breadth-first from the vulnerable installs towards the roots: <c>next[i]</c> is the step from node i towards the
    /// closest target, so following it from a root gives its shortest path; <c>distance[i]</c> is -1 where none leads.
    /// </summary>
    private (int[] Next, int[] Distance) TowardsTargets(List<int> targets, List<int>?[] parents)
    {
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

        return (next, distance);
    }

    /// <summary>
    /// The dependencies with <see cref="Dependency.DependsOn"/> filled in from the graph, and the same
    /// package and version installed in several places merged into one (direct if any install is).
    /// Order is kept, by first install.
    /// </summary>
    public IReadOnlyList<Dependency> Link(IReadOnlyList<Dependency> dependencies)
    {
        ArgumentNullException.ThrowIfNull(dependencies);

        var children = ChildrenByPackage();

        var merged = new Dictionary<(string Name, string Version), Dependency>(KeyComparer.Instance);
        var order = new List<(string Name, string Version)>();
        foreach (var dependency in dependencies)
        {
            var key = (dependency.Ecosystem.NormalizePackageName(dependency.Name), dependency.Version);
            if (merged.TryGetValue(key, out var existing))
            {
                merged[key] = existing with { IsDirect = existing.IsDirect || dependency.IsDirect };
                continue;
            }

            order.Add(key);
            merged[key] = dependency with
            {
                DependsOn = children.TryGetValue(key, out var set)
                    ? [.. set.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ThenBy(c => c.Version, StringComparer.Ordinal)]
                    : [],
            };
        }

        return [.. order.Select(k => merged[k])];
    }

    /// <summary>(normalized name, version) -> children of every install of it. Local projects have no version and are not dependencies.</summary>
    private Dictionary<(string Name, string Version), HashSet<PackageRef>> ChildrenByPackage()
    {
        var children = new Dictionary<(string Name, string Version), HashSet<PackageRef>>(KeyComparer.Instance);
        foreach (var node in nodes)
        {
            if (node.Package.Version is not { } version)
            {
                continue;
            }

            var key = (node.NormalizedName, version);
            if (!children.TryGetValue(key, out var set))
            {
                children[key] = set = new HashSet<PackageRef>(PackageRefComparer.Instance);
            }

            set.UnionWith(node.Children.Select(child => nodes[child].Package).Where(package => package.Version is not null));
        }

        return children;
    }

    private sealed class KeyComparer : IEqualityComparer<(string Name, string Version)>
    {
        public static readonly KeyComparer Instance = new();

        public bool Equals((string Name, string Version) x, (string Name, string Version) y) =>
            StringComparer.Ordinal.Equals(x.Name, y.Name) && StringComparer.OrdinalIgnoreCase.Equals(x.Version, y.Version);

        public int GetHashCode((string Name, string Version) obj) =>
            HashCode.Combine(StringComparer.Ordinal.GetHashCode(obj.Name), StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Version));
    }

    private sealed class PackageRefComparer : IEqualityComparer<PackageRef>
    {
        public static readonly PackageRefComparer Instance = new();

        public bool Equals(PackageRef? x, PackageRef? y) =>
            x is not null && y is not null
            && StringComparer.OrdinalIgnoreCase.Equals(x.Name, y.Name) && StringComparer.OrdinalIgnoreCase.Equals(x.Version, y.Version);

        public int GetHashCode(PackageRef obj) =>
            HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Name), StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Version ?? string.Empty));
    }

    private sealed class Node(PackageRef package, string normalizedName, bool isRoot)
    {
        public PackageRef Package { get; } = package;

        public string NormalizedName { get; } = normalizedName;

        public bool IsRoot { get; set; } = isRoot;

        public HashSet<int> Children { get; } = [];
    }
}
