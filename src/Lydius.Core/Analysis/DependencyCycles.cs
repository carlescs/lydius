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
        var search = new Tarjan(Successors(edges));
        foreach (var start in search.Nodes)
        {
            search.Visit(start);
        }

        return search.Components;
    }

    /// <summary>Each node's targets, self-edges left out; every node is a key.</summary>
    private static Dictionary<string, List<string>> Successors(IEnumerable<UploadedArchitectureEdge> edges)
    {
        var successors = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var edge in edges.Where(e => !string.Equals(e.Source, e.Target, StringComparison.Ordinal)))
        {
            if (!successors.TryGetValue(edge.Source, out var targets))
            {
                successors[edge.Source] = targets = [];
            }

            targets.Add(edge.Target);
            successors.TryAdd(edge.Target, []);
        }

        return successors;
    }

    private sealed class Tarjan(Dictionary<string, List<string>> successors)
    {
        private readonly Dictionary<string, int> index = new(StringComparer.Ordinal);
        private readonly Dictionary<string, int> lowLink = new(StringComparer.Ordinal);
        private readonly HashSet<string> onStack = new(StringComparer.Ordinal);
        private readonly Stack<string> stack = new();
        private readonly Stack<(string Node, int Child)> work = new();
        private int next;

        public IEnumerable<string> Nodes => successors.Keys.Order(StringComparer.Ordinal);

        public List<List<string>> Components { get; } = [];

        public void Visit(string start)
        {
            if (index.ContainsKey(start))
            {
                return;
            }

            Enter(start);
            while (work.Count > 0)
            {
                var (node, child) = work.Pop();
                var targets = successors[node];
                if (child < targets.Count)
                {
                    work.Push((node, child + 1));
                    Follow(node, targets[child]);
                }
                else
                {
                    Leave(node);
                }
            }
        }

        private void Enter(string node)
        {
            index[node] = lowLink[node] = next++;
            stack.Push(node);
            onStack.Add(node);
            work.Push((node, 0));
        }

        private void Follow(string node, string target)
        {
            if (!index.TryGetValue(target, out var targetIndex))
            {
                Enter(target);
            }
            else if (onStack.Contains(target))
            {
                lowLink[node] = Math.Min(lowLink[node], targetIndex);
            }
        }

        /// <summary>All of a node's targets are done: pass its low link to its parent, and pop its component if it is a root.</summary>
        private void Leave(string node)
        {
            if (work.TryPeek(out var parent))
            {
                lowLink[parent.Node] = Math.Min(lowLink[parent.Node], lowLink[node]);
            }

            if (lowLink[node] != index[node])
            {
                return;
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
                Components.Add(component);
            }
        }
    }
}
