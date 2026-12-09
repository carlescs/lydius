import { ruleDefinitions } from '../../../testing/fixtures';
import { groupRules, RuleDefinition } from './rule.model';

describe('groupRules', () => {
  it('groups rules by plugin, dependencies last, and each plugin by group', () => {
    const groups = groupRules(ruleDefinitions());

    expect(groups.map((g) => g.label)).toEqual(['C# rules', 'Secrets', 'Dependencies']);
    const csharp = groups[0];
    expect(csharp.sections.map((s) => [s.label, s.rules.map((r) => r.id)])).toEqual([
      ['Cryptography', ['csharp/weak-hash']],
      ['Injection', ['csharp/sql-injection']],
      ['Maintainability', ['csharp/cyclomatic-complexity', 'csharp/cognitive-complexity']],
    ]);
    expect(csharp.rules.map((r) => r.id)).toEqual(
      csharp.sections.flatMap((s) => s.rules.map((r) => r.id)),
    );
    expect(groups[1].sections).toEqual([{ label: null, rules: [ruleDefinitions().at(-1)] }]);
  });

  it("lists a plugin's rules without a group after the groups, as Other", () => {
    const [sql, weakHash] = ruleDefinitions().filter((r) => r.pluginId === 'lydius.csharp');
    const ungrouped: RuleDefinition = { ...weakHash, group: '  ' };

    const [csharp] = groupRules([ungrouped, sql]);

    expect(csharp.sections.map((s) => [s.label, s.rules.map((r) => r.id)])).toEqual([
      ['Injection', ['csharp/sql-injection']],
      ['Other', ['csharp/weak-hash']],
    ]);
  });
});
