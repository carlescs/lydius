using Lydius.Core.Findings;

namespace Lydius.Core.Rules;

/// <summary>
/// Rule ids every host understands. The rules themselves come from plugins, which describe themselves (see
/// <c>Lydius.Plugins.IRuleRegistry</c> and ADR 0040); only the dependency advisories are built in.
/// </summary>
public static class RuleCatalog
{
    /// <summary>Stands for every dependency advisory: SCA findings carry the advisory id as their rule id.</summary>
    public const string VulnerableDependencyId = "sca/vulnerable-dependency";

    /// <summary>Starts the rule id of every finding read from an ESLint report: <c>eslint/</c> and ESLint's rule id (ADR 0064).</summary>
    public const string ESLintRulePrefix = "eslint/";

    /// <summary>Whether a rule id is an ESLint rule's, read from a report rather than run by a plugin.</summary>
    public static bool IsESLintRule(string ruleId) => ruleId.StartsWith(ESLintRulePrefix, StringComparison.Ordinal);

    /// <summary>Starts the rule id of every error or warning of the C# compiler: <c>compiler/</c> and its id, e.g. <c>compiler/CS0168</c> (ADR 0081).</summary>
    public const string CompilerRulePrefix = "compiler/";

    /// <summary>Whether a rule id is a compiler error or warning, rather than a rule run by a plugin.</summary>
    public static bool IsCompilerRule(string ruleId) => ruleId.StartsWith(CompilerRulePrefix, StringComparison.Ordinal);

    /// <summary>The catalog id that turns a finding on or off: its rule id, or <see cref="VulnerableDependencyId"/> for advisories.</summary>
    public static string CatalogIdFor(FindingKind kind, string ruleId) => kind == FindingKind.Sca ? VulnerableDependencyId : ruleId;

    /// <summary>Whether a finding's rule is on, given the ids a project turned off. Rules nobody turned off are always on.</summary>
    public static bool IsEnabled(FindingKind kind, string ruleId, IReadOnlyCollection<string> disabled) =>
        disabled.Count == 0 || !disabled.Contains(CatalogIdFor(kind, ruleId));

    /// <summary>The OSV page of an advisory.</summary>
    public static string AdvisoryHelpUri(string advisoryId) => $"https://osv.dev/vulnerability/{Uri.EscapeDataString(advisoryId)}";
}
