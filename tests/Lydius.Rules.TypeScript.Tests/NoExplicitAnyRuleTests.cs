using System.Text.Json;
using Lydius.Analyzers.TypeScript;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript.Tests;

public sealed class NoExplicitAnyRuleTests
{
    private const string RuleId = NoExplicitAnyRule.RuleId;

    [Fact]
    public void Reports_a_parameter_with_low_severity_line_and_help_link()
    {
        const string Code = """
            export function save(
              payload: any,
            ) {
              return payload;
            }
            """;

        var finding = Assert.Single(Analyze(Code), f => f.RuleId == RuleId);

        Assert.Equal(Severity.Low, finding.Severity);
        Assert.Equal(2, finding.Location.StartLine);
        Assert.Equal(new Uri("https://typescript-eslint.io/rules/no-explicit-any/"), finding.HelpUri);
        Assert.Contains("parameter 'payload'", finding.Message, StringComparison.Ordinal);
        Assert.Contains("'unknown'", finding.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("function f(...args: any[]) {}", "parameter 'args'")]
    [InlineData("function f(): any { return 1; }", "a return type")]
    [InlineData("let value: any;", "variable 'value'")]
    [InlineData("class C { cache: any; }", "field 'cache'")]
    [InlineData("interface I { data: any; }", "property 'data'")]
    [InlineData("const x = y as any;", "a type assertion")]
    [InlineData("type Json = Record<string, any>;", "type 'Json'")]
    [InlineData("function f<T = any>() {}", "type parameter 'T'")]
    [InlineData("try {} catch (e: any) {}", "a catch clause variable")]
    public void Names_where_the_any_is(string code, string where) =>
        Assert.Contains(where, Assert.Single(Analyze(code), f => f.RuleId == RuleId).Message, StringComparison.Ordinal);

    [Fact]
    public void Reports_each_declaration_once_however_many_anys_it_holds()
    {
        var findings = Analyze("function f(a: Map<any, any>, b: any): any { let c: any[] = []; return [a, b, c]; }")
            .Where(f => f.RuleId == RuleId)
            .ToList();

        Assert.Equal(4, findings.Count);
        Assert.Equal(4, findings.Select(f => f.Fingerprint).Distinct().Count());
    }

    [Fact]
    public void Top_level_declarations_get_distinct_fingerprints()
    {
        var findings = Analyze("let a: any;\nlet b: any;\nconst c = d as any;\nconst e = f as any;").Where(f => f.RuleId == RuleId).ToList();

        Assert.Equal(4, findings.Select(f => f.Fingerprint).Distinct().Count());
    }

    [Fact]
    public void Fingerprint_survives_moving_the_code()
    {
        var first = Assert.Single(Analyze("function f(x: any) { return x; }"), f => f.RuleId == RuleId);
        var moved = Assert.Single(Analyze("\n\n// moved\nfunction f(x: any) { return x; }"), f => f.RuleId == RuleId);

        Assert.NotEqual(first.Location.StartLine, moved.Location.StartLine);
        Assert.Equal(first.Fingerprint, moved.Fingerprint);
    }

    [Fact]
    public void Rest_parameters_are_reported_unless_the_project_ignores_them()
    {
        const string Code = "function f(...args: any[]) { return args; } function g(x: any) { return x; }";

        Assert.Equal(2, Analyze(Code).Count(f => f.RuleId == RuleId));

        var ignoring = Analyze(Code, ignoreRestArgs: true).Where(f => f.RuleId == RuleId).ToList();
        Assert.Contains("parameter 'x'", Assert.Single(ignoring).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Works_in_tsx()
    {
        var findings = Analyze("export const View = (props: any) => <div>{props.title}</div>;", dialect: TsDialect.Tsx);

        Assert.Single(findings, f => f.RuleId == RuleId);
    }

    private static List<Finding> Analyze(string code, bool ignoreRestArgs = false, TsDialect dialect = TsDialect.TypeScript)
    {
        var settings = new Dictionary<string, JsonElement>
        {
            [NoExplicitAnyRule.IgnoreRestArgsParameter] = JsonSerializer.SerializeToElement(ignoreRestArgs),
        };
        var rules = RuleFactory.Create<ITypeScriptRule>(
            typeof(NoExplicitAnyRule).Assembly,
            rule => new RuleParameters(rule.Parameters, rule.Id == RuleId ? settings : null));
        return new TypeScriptAnalyzer(rules).Analyze("code.ts", code, dialect, TestContext.Current.CancellationToken);
    }
}
