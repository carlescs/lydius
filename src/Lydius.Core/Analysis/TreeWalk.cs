namespace Lydius.Core.Analysis;

/// <summary>Walks syntax trees without recursion, so deeply nested files cannot overflow the stack.</summary>
public static class TreeWalk
{
    /// <summary>The nodes below <paramref name="root"/> in document order (pre-order), without recursion.</summary>
    /// <param name="children">A node's children, in order.</param>
    public static IEnumerable<T> Descendants<T>(T root, Func<T, IReadOnlyList<T>> children)
    {
        ArgumentNullException.ThrowIfNull(children);
        var pending = new Stack<T>();
        PushReversed(pending, children(root));
        while (pending.TryPop(out var current))
        {
            yield return current;
            PushReversed(pending, children(current));
        }
    }

    private static void PushReversed<T>(Stack<T> stack, IReadOnlyList<T> items)
    {
        for (var i = items.Count - 1; i >= 0; i--)
        {
            stack.Push(items[i]);
        }
    }
}
