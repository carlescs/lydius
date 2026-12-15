using Lydius.Core.Findings;
using Lydius.Core.Rules;

namespace Lydius.Plugins.Tests;

/// <summary>Which rules a project runs: its state, else the server's, else the rule's own (ADR 0069).</summary>
public sealed class RuleSelectionTests
{
    private static readonly FakeRegistry Registry = new(
        new RuleDefinition("test/on", FindingKind.Sast, "On", "", Severity.Low),
        new RuleDefinition("test/off", FindingKind.Sast, "Off", "", Severity.Low) { EnabledByDefault = false });

    private static readonly RuleDefinition On = Registry.Find("test/on")!;
    private static readonly RuleDefinition Off = Registry.Find("test/off")!;

    private static RuleStates States(params (string Id, RuleState State)[] states) =>
        new(states.ToDictionary(s => s.Id, s => s.State));

    [Fact]
    public void Without_states_rules_follow_their_default()
    {
        Assert.True(RuleSelection.IsEnabled(On, null, null));
        Assert.False(RuleSelection.IsEnabled(Off, States(), States()));
        Assert.Equal(["test/off"], RuleSelection.DisabledRules(Registry, null, null));
    }

    [Fact]
    public void The_server_state_replaces_the_default()
    {
        var server = States(("test/on", RuleState.Disabled), ("test/off", RuleState.Enabled));

        Assert.False(RuleSelection.IsEnabled(On, server, null));
        Assert.True(RuleSelection.IsEnabled(Off, server, null));
        Assert.Equal(["test/on"], RuleSelection.DisabledRules(Registry, server, States()));
    }

    [Fact]
    public void The_project_state_replaces_the_server_state()
    {
        var server = States(("test/on", RuleState.Disabled), ("test/off", RuleState.Enabled));
        var project = States(("test/on", RuleState.Enabled), ("test/off", RuleState.Disabled));

        Assert.True(RuleSelection.IsEnabled(On, server, project));
        Assert.False(RuleSelection.IsEnabled(Off, server, project));
        Assert.Equal(["test/off"], RuleSelection.DisabledRules(Registry, server, project));
    }

    [Fact]
    public void Rules_no_plugin_lists_are_off_only_when_a_state_says_so()
    {
        var server = States(("gone/a", RuleState.Disabled), ("gone/b", RuleState.Disabled));
        var project = States(("gone/b", RuleState.Enabled), ("gone/c", RuleState.Disabled));

        Assert.Equal(["gone/a", "gone/c", "test/off"], RuleSelection.DisabledRules(Registry, server, project));
    }

    private sealed class FakeRegistry(params RuleDefinition[] rules) : IRuleRegistry
    {
        public IReadOnlyList<RuleDefinition> All => rules;

        public IReadOnlyList<PluginInfo> Plugins => [];

        public IReadOnlyList<PluginProblem> Problems => [];

        public RuleDefinition? Find(string id) => rules.FirstOrDefault(r => r.Id == id);
    }
}
