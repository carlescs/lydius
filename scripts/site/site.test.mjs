import { test } from 'node:test';
import assert from 'node:assert/strict';
import { parseConstants, parseRules } from './rules.mjs';
import { renderIndex, renderRules } from './render.mjs';

const source = `
[LydiusRule(
    "csharp/xxe",
    FindingKind.Sast,
    "XML external entities",
    Severity.High,
    "XML parsers given a resolver, " +
    "and DTD processing (Medium).",
    HelpUri = "https://cwe.mitre.org/data/definitions/611.html",
    Group = "Injection")]
public sealed class A {}
[LydiusRule(RuleId, FindingKind.Sast, "Complexity (a, b)", Severity.Low, "Too \\"complex\\".")]
public sealed class B { public const string RuleId = "csharp/complexity"; }
`;

test('parses attributes, joined strings, escapes and constant ids', () => {
  const rules = parseRules(source, parseConstants(source));
  assert.equal(rules.length, 2);
  assert.deepEqual(rules[0], {
    id: 'csharp/xxe', kind: 'Sast', name: 'XML external entities', severity: 'High',
    description: 'XML parsers given a resolver, and DTD processing (Medium).',
    group: 'Injection', helpUri: 'https://cwe.mitre.org/data/definitions/611.html',
  });
  assert.equal(rules[1].id, 'csharp/complexity');
  assert.equal(rules[1].name, 'Complexity (a, b)');
  assert.equal(rules[1].description, 'Too "complex".');
});

test('constants of the same name in different classes resolve by class', () => {
  const constants = parseConstants(`
public sealed class CSharpAnalyzer { public const string CredentialRuleId = "csharp/hardcoded-credential"; }
public sealed class JavaAnalyzer { public const string CredentialRuleId = "java/hardcoded-credential"; }
`);
  const rules = parseRules(`
[LydiusRule(CSharpAnalyzer.CredentialRuleId, FindingKind.Sast, "A", Severity.High, "A.")]
public sealed class A {}
[LydiusRule(JavaAnalyzer.CredentialRuleId, FindingKind.Sast, "B", Severity.High, "B.")]
public sealed class B {}
`, constants);
  assert.deepEqual(rules.map((r) => r.id), ['csharp/hardcoded-credential', 'java/hardcoded-credential']);
});

test('fills counts into the index and escapes the rules page', () => {
  const rules = parseRules(source, parseConstants(source));
  assert.equal(renderIndex('{{ruleCount}} / {{count:csharp}}', rules), '2 / 2');
  assert.throws(() => renderIndex('{{count:css}}', rules));
  const html = renderRules([{ ...rules[0], description: '<script>x</script>' }]);
  assert.ok(!html.includes('<script>x'));
});
