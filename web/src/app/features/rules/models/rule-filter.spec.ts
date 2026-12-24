import { ruleDefinitions } from '../../../testing/fixtures';
import { filterRules, RuleFilter, ruleFilterChips, toRuleFilter } from './rule-filter';
import { defaultState, RuleDefinition } from './rule.model';

describe('rule filters', () => {
  const rules: RuleDefinition[] = ruleDefinitions().map((rule) => ({
    ...rule,
    isSecurityHotspot: rule.id === 'csharp/weak-hash',
    isCodeSmell: rule.id.endsWith('-complexity'),
  }));
  const find = (filter: RuleFilter) =>
    filterRules(rules, filter, {
      state: defaultState,
      severity: (rule) => rule.severity,
      changed: (rule) => rule.id === 'secret/jwt',
    }).map((rule) => rule.id);

  it('narrows by plugin, type, status, severity, change and text together', () => {
    expect(find({})).toHaveLength(rules.length);
    expect(find({ plugin: 'lydius.secrets' })).toEqual(['secret/jwt']);
    expect(find({ type: 'hotspots' })).toEqual(['csharp/weak-hash']);
    expect(find({ type: 'advisories' })).toEqual(['sca/vulnerable-dependency']);
    expect(find({ type: 'smells', status: 'Disabled' })).toEqual(['csharp/cognitive-complexity']);
    expect(find({ changed: true })).toEqual(['secret/jwt']);
    expect(find({ plugin: 'lydius.csharp', q: 'INJECTION' })).toEqual(['csharp/sql-injection']);
    expect(find({ plugin: 'lydius.secrets', type: 'smells' })).toEqual([]);
  });

  it('reads query parameters and leaves out what it does not know', () => {
    const params = { q: ' sql ', plugin: '', type: 'bugs', status: 'Enabled', severity: 'Worst' };
    expect(toRuleFilter({ ...params, changed: 'true' })).toEqual({
      q: 'sql',
      status: 'Enabled',
      changed: true,
    });
  });

  it('names the filters that are set', () => {
    const chips = ruleFilterChips({ q: 'sql', plugin: 'a', type: 'smells' }, [
      { value: 'a', label: 'C# rules' },
    ]);
    expect(chips).toEqual([
      { key: 'q', label: '“sql”' },
      { key: 'plugin', label: 'C# rules' },
      { key: 'type', label: 'Code smells' },
    ]);
  });
});
