using Lydius.Core.Contracts;

namespace Lydius.Core.Analysis;

/// <summary>A group of modules or types that depend on each other, directly or through one another (ADR 0071).</summary>
/// <param name="Language">The language of its members; edges never cross languages.</param>
/// <param name="Members">Module names or type keys (<c>Namespace::Name</c>), sorted.</param>
public sealed record DependencyCycle(string Language, IReadOnlyList<string> Members);

/// <summary>
/// Finds dependency cycles: the strongly connected components with more than one member of a language's module or
/// type edges (ADR 0071). A node depending on itself is not a cycle.
/// </summary>
public static class DependencyCycles
{
    /// <summary>The cycles in <paramref name="edges"/>, largest first, then by language and first member.</summary>
    public static IReadOnlyList<DependencyCycle> Find(IEnumerable<UploadedArchitectureEdge> edges)
    {
        ArgumentNullException.ThrowIfNull(edges);

        var cycles = new List<DependencyCycle>();
        foreach (var language in edges.GroupBy(e => e.Language, StringComparer.Ordinal))
        {
            foreach (var component in StronglyConnected(language))
            {
                component.Sort(StringComparer.Ordinal);
                cycles.Add(new DependencyCycle(language.Key, component));
            }
        }

        return
        [
            .. cycles
                .OrderByDescending(c => c.Members.Count)
                .ThenBy(c => c.Language, StringComparer.Ordinal)
                .ThenBy(c => c.Members[0], StringComparer.Ordinal),
        ];
    }

    /// <summary>Tarjan's algorithm, iterative so deep graphs cannot overflow the stack; only components of two or more.</summary>
    private static List<List<string>> StronglyConnected(IEnumerable<UploadedArchitectureEdge> edges)
    {
        var successors = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var edge in edges)
        {
            if (string.Equals(edge.Source, edge.Target, StringComparison.Ordinal))
            {
                continue;
            }

            if (!successors.TryGetValue(edge.Source, out var targets))
            {
                successors[edge.Source] = targets = [];
            }

            targets.Add(edge.Target);
            successors.TryAdd(edge.Target, []);
        }

        var index = new Dictionary<string, int>(StringComparer.Ordinal);
        var lowLink = new Dictionary<string, int>(StringComparer.Ordinal);
        var onStack = new HashSet<string>(StringComparer.Ordinal);
        var stack = new Stack<string>();
        var components = new List<List<string>>();
        var next = 0;

        foreach (var start in successors.Keys.Order(StringComparer.Ordinal))
        {
            if (index.ContainsKey(start))
            {
                continue;
            }

            var work = new Stack<(string Node, int Child)>();
            work.Push((start, 0));
            index[start] = lowLink[start] = next++;
            stack.Push(start);
            onStack.Add(start);

            while (work.Count > 0)
            {
                var (node, child) = work.Pop();
                var targets = successors[node];
                if (child < targets.Count)
                {
                    work.Push((node, child + 1));
                    var target = targets[child];
                    if (!index.TryGetValue(target, out var targetIndex))
                    {
                        index[target] = lowLink[target] = next++;
                        stack.Push(target);
                        onStack.Add(target);
                        work.Push((target, 0));
                    }
                    else if (onStack.Contains(target))
                    {
                        lowLink[node] = Math.Min(lowLink[node], targetIndex);
                    }

                    continue;
                }

                if (work.TryPeek(out var parent))
                {
                    lowLink[parent.Node] = Math.Min(lowLink[parent.Node], lowLink[node]);
                }

                if (lowLink[node] != index[node])
                {
                    continue;
                }

                var component = new List<string>();
                string member;
                do
                {
                    member = stack.Pop();
                    onStack.Remove(member);
                    component.Add(member);
                }
                while (!string.Equals(member, node, StringComparison.Ordinal));

                if (component.Count > 1)
                {
                    components.Add(component);
                }
            }
        }

        return components;
    }
}
