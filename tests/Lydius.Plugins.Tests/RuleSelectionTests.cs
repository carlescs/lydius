using Lydius.Core.Findings;

namespace Lydius.Plugins.Tests;

/// <summary>Which rules a project runs, from its two stored lists (ADR 0069).</summary>
public sealed class RuleSelectionTests
{
    private static readonly FakeRegistry Registry = new(
        new RuleDefinition("test/on", FindingKind.Sast, "On", "", Severity.Low),
        new RuleDefinition("test/other", FindingKind.Sast, "Other", "", Severity.Low),
        new RuleDefinition("test/off", FindingKind.Sast, "Off", "", Severity.Low) { EnabledByDefault = false },
        new RuleDefinition("test/quiet", FindingKind.Sast, "Quiet", "", Severity.Low) { EnabledByDefault = false });

    [Fact]
    public void Rules_off_by_default_are_off_until_turned_on()
    {
        Assert.Equal(["test/off", "test/quiet"], RuleSelection.DisabledRules(Registry, [], []));
        Assert.Equal(["test/off", "test/on"], RuleSelection.DisabledRules(Registry, ["test/on"], ["test/quiet"]));
        Assert.Equal(["test/on"], RuleSelection.DisabledRules(Registry, ["test/on", "test/on"], ["test/off", "test/quiet"]));
    }

    [Fact]
    public void Splits_the_rules_a_client_wants_off_into_the_stored_lists()
    {
        Assert.Equal(Pair(["test/on"], ["test/quiet"]), Pair(RuleSelection.Split(Registry, ["test/on", "test/off"], [])));
        Assert.Equal(Pair([], ["test/off", "test/quiet"]), Pair(RuleSelection.Split(Registry, [], ["test/off"])));
        Assert.Equal(Pair([], []), Pair(RuleSelection.Split(Registry, ["test/off", "test/quiet"], ["test/off"])));
    }

    [Fact]
    public void What_the_client_sees_round_trips()
    {
        var shown = RuleSelection.DisabledRules(Registry, ["test/other"], ["test/off"]);
        Assert.Equal(Pair(["test/other"], ["test/off"]), Pair(RuleSelection.Split(Registry, shown, ["test/off"])));
    }

    [Fact]
    public void Rules_no_plugin_lists_keep_their_selection()
    {
        // A rule of a plugin that is not loaded stays on when the client, which cannot list it, leaves it out...
        Assert.Equal(Pair([], ["gone/rule", "test/off", "test/quiet"]), Pair(RuleSelection.Split(Registry, [], ["gone/rule"])));
        Assert.DoesNotContain("gone/rule", RuleSelection.DisabledRules(Registry, [], ["gone/rule"]));

        // ...and goes off when it sends it.
        Assert.Equal(Pair(["gone/rule"], ["test/off", "test/quiet"]), Pair(RuleSelection.Split(Registry, ["gone/rule"], ["gone/rule"])));
    }

    /// <summary>Both lists as one string, which compares by value.</summary>
    private static string Pair((List<string> Disabled, List<string> Enabled) split) =>
        $"off: [{string.Join(", ", split.Disabled)}] on: [{string.Join(", ", split.Enabled)}]";

    private static string Pair(string[] disabled, string[] enabled) => Pair(([.. disabled], [.. enabled]));

    private sealed class FakeRegistry(params RuleDefinition[] rules) : IRuleRegistry
    {
        public IReadOnlyList<RuleDefinition> All => rules;

        public IReadOnlyList<PluginInfo> Plugins => [];

        public IReadOnlyList<PluginProblem> Problems => [];

        public RuleDefinition? Find(string id) => rules.FirstOrDefault(r => r.Id == id);
    }
}
