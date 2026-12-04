import { dependency } from '../../../testing/fixtures';
import { buildGraph, leadingTo, matches, worstBelow } from './dependency-graph';

describe('dependency graph', () => {
  // app -> mkdirp -> minimist (critical); app -> lodash; orphan -> lodash; loop-a <-> loop-b
  const items = [
    dependency({ id: 1, name: 'mkdirp', dependsOn: [2, 99] }),
    dependency({
      id: 2,
      name: 'minimist',
      isDirect: false,
      advisories: [{ id: 'GHSA-1', severity: 'Critical', findingId: 10 }],
    }),
    dependency({ id: 3, name: 'lodash' }),
    dependency({ id: 4, name: 'orphan', isDirect: false, dependsOn: [3] }),
    dependency({ id: 5, name: 'loop-b', isDirect: false, dependsOn: [6] }),
    dependency({ id: 6, name: 'loop-a', isDirect: false, dependsOn: [5] }),
    dependency({ id: 7, name: 'Zeta', manifestPath: 'api/packages.lock.json', ecosystem: 'NuGet' }),
  ];

  it('starts each lockfile from its direct dependencies, then packages nothing leads to', () => {
    const graph = buildGraph(items);

    // npm first, then NuGet.
    expect(graph.lockfiles.map((l) => [l.ecosystem, l.path])).toEqual([
      ['npm', 'package-lock.json'],
      ['NuGet', 'api/packages.lock.json'],
    ]);
    const npm = graph.lockfiles[0];
    expect(npm.direct.map((d) => d.name)).toEqual(['lodash', 'mkdirp']);
    expect(npm.unreached.map((d) => d.name)).toEqual(['loop-a', 'orphan']);
    expect(graph.children.get(1)).toEqual([2]); // unknown ids are dropped
  });

  it('finds every package leading to a match', () => {
    const graph = buildGraph(items);

    expect([...leadingTo(graph, new Set([3]))].sort()).toEqual([3, 4]);
  });

  it('flags the packages that pull in a vulnerable one', () => {
    const below = worstBelow(buildGraph(items));

    expect([...below.entries()]).toEqual([[1, 'Critical']]);
  });

  it('matches by ecosystem, name, lockfile and advisories', () => {
    expect(matches(items[6], { ecosystem: 'NuGet', vulnerableOnly: false })).toBe(true);
    expect(matches(items[0], { ecosystem: 'NuGet', vulnerableOnly: false })).toBe(false);
    expect(matches(items[1], { query: 'MINI', vulnerableOnly: true })).toBe(true);
    expect(matches(items[0], { query: 'mini', vulnerableOnly: false })).toBe(false);
    expect(matches(items[0], { vulnerableOnly: true })).toBe(false);
    expect(matches(items[6], { lockfile: 'package-lock.json', vulnerableOnly: false })).toBe(false);
  });
});
