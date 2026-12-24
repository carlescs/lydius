import { signal } from '@angular/core';
import { ruleDefinitions } from '../../../testing/fixtures';
import { OPEN_UP_TO, RuleDisclosure } from './rule-disclosure';
import { groupRules, RuleDefinition } from './rule.model';

describe('RuleDisclosure', () => {
  const template = ruleDefinitions().find((rule) => rule.id === 'csharp/sql-injection')!;
  const rules = (count: number, plugin = 'a'): RuleDefinition[] =>
    Array.from({ length: count }, (_, i) => ({
      ...template,
      id: `${plugin}/${i}`,
      pluginId: plugin,
      pluginName: plugin,
      group: i % 2 ? 'Odd' : 'Even',
    }));
  const create = (list: RuleDefinition[]) => {
    const groups = signal(groupRules(list));
    const filter = signal('');
    return { groups, filter, open: new RuleDisclosure(groups, filter) };
  };

  it('opens a short list', () => {
    const { groups, open } = create([...rules(10), ...rules(10, 'b')]);
    for (const group of groups()) {
      expect(open.isOpen(group)).toBe(true);
      expect(open.isOpen(group, group.sections[0])).toBe(true);
    }
  });

  it('closes a long one, but for the groups of a small plugin', () => {
    const { groups, open } = create([...rules(OPEN_UP_TO + 1), ...rules(4, 'b')]);
    const [big, small] = groups();
    expect(open.isOpen(big)).toBe(false);
    expect(open.isOpen(big, big.sections[0])).toBe(false);
    expect(open.isOpen(small)).toBe(false);
    expect(open.isOpen(small, small.sections[0])).toBe(true);
  });

  it('opens the only plugin, with its groups closed when they are many', () => {
    const { groups, open } = create(rules(OPEN_UP_TO + 1));
    expect(open.isOpen(groups()[0])).toBe(true);
    expect(open.isOpen(groups()[0], groups()[0].sections[0])).toBe(false);
  });

  it('remembers what the user opens until the filters change', () => {
    const { groups, filter, open } = create([...rules(OPEN_UP_TO + 1), ...rules(4, 'b')]);
    const [big] = groups();
    open.toggle(big);
    open.toggle(big, big.sections[1]);
    expect(open.isOpen(big)).toBe(true);
    expect([open.isOpen(big, big.sections[0]), open.isOpen(big, big.sections[1])]).toEqual([
      false,
      true,
    ]);
    filter.set('sql');
    expect(open.isOpen(big)).toBe(false);
  });
});
