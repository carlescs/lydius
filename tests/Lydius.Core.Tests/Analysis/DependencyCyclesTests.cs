using Lydius.Core.Analysis;
using Lydius.Core.Contracts;

namespace Lydius.Core.Tests.Analysis;

public sealed class DependencyCyclesTests
{
    private static UploadedArchitectureEdge Edge(string source, string target, string language = "csharp") =>
        new(source, target, language);

    [Fact]
    public void Finds_no_cycle_in_a_layered_graph()
    {
        var cycles = DependencyCycles.Find([Edge("Api", "Core"), Edge("Api", "Data"), Edge("Data", "Core")]);

        Assert.Empty(cycles);
    }

    [Fact]
    public void Ignores_a_node_that_depends_on_itself()
    {
        Assert.Empty(DependencyCycles.Find([Edge("Core", "Core")]));
    }

    [Fact]
    public void Finds_each_cycle_with_its_members_sorted_and_the_largest_first()
    {
        var cycles = DependencyCycles.Find(
        [
            Edge("A", "B"),
            Edge("B", "A"),
            Edge("C", "D"),
            Edge("D", "E"),
            Edge("E", "C"),
            Edge("E", "F"),
            Edge("A", "C"),
        ]);

        Assert.Collection(
            cycles,
            c => Assert.Equal(["C", "D", "E"], c.Members),
            c => Assert.Equal(["A", "B"], c.Members));
    }

    [Fact]
    public void Keeps_languages_apart()
    {
        var cycles = DependencyCycles.Find(
        [
            Edge("app", "lib", "typescript"),
            Edge("lib", "app", "csharp"),
            Edge("x", "y", "typescript"),
            Edge("y", "x", "typescript"),
        ]);

        var cycle = Assert.Single(cycles);
        Assert.Equal("typescript", cycle.Language);
        Assert.Equal(["x", "y"], cycle.Members);
    }

    [Fact]
    public void Handles_long_chains_without_recursion()
    {
        const int length = 50_000;
        var edges = Enumerable.Range(0, length).Select(i => Edge($"n{i}", $"n{(i + 1) % length}"));

        var cycle = Assert.Single(DependencyCycles.Find(edges));

        Assert.Equal(length, cycle.Members.Count);
    }
}
