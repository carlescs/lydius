using Lydius.Core.Findings;
using Lydius.Core.Rules;
using Lydius.Plugins;

namespace Lydius.Api.Dashboard;

/// <summary>
/// The group a finding is listed under when grouping by rule group (ADR 0058): the rule's own group, else a fallback
/// for dependency advisories ("Dependencies"), secrets ("Secrets"), messages read from ESLint reports ("ESLint"; ADR 0064),
/// compiler errors and warnings ("Compiler"; ADR 0081) and rules without a group or no longer known ("Other").
/// </summary>
internal static class RuleGroups
{
    public const string Dependencies = "Dependencies";
    public const string Secrets = "Secrets";
    public const string ESLint = "ESLint";
    public const string Compiler = "Compiler";
    public const string Other = "Other";

    public static string Of(IRuleRegistry rules, FindingKind kind, string ruleId) =>
        kind switch
        {
            FindingKind.Sca => Dependencies,
            FindingKind.Secret => Secrets,
            _ when RuleCatalog.IsESLintRule(ruleId) => ESLint,
            _ when RuleCatalog.IsCompilerRule(ruleId) => Compiler,
            _ => rules.Find(ruleId)?.Group ?? Other,
        };
}
