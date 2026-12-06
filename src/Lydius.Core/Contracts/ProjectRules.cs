using Lydius.Core.Rules;

namespace Lydius.Core.Contracts;

/// <summary>
/// Response of <c>GET /api/project/rules</c>: the rules the token's project turned off (catalog ids, see <c>RuleCatalog</c>)
/// and the highest cyclomatic complexity a method may have before <c>csharp/cyclomatic-complexity</c> reports it.
/// </summary>
public sealed record ProjectRulesResponse(
    IReadOnlyList<string> DisabledRules,
    int MaxCyclomaticComplexity = ComplexityLimits.Default);
