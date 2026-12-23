import { dependency } from '../../../testing/fixtures';
import {
  buildDiagramData,
  buildGraph,
  filterDiagramData,
  leadingTo,
  matches,
  worstBelow,
} from './dependency-graph';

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

  it('builds diagram nodes and directed links for all packages and filtered subgraphs', () => {
    const all = buildDiagramData(items, { vulnerableOnly: false });
    expect(all.nodes).toHaveLength(7);
    expect(all.links.map((l) => l.id)).toEqual(['1->2', '6->5', '5->6', '4->3']);
    expect(all.byId.get(1)?.worstBelow).toBe('Critical');
    expect(all.byId.get(2)?.parentIds).toEqual([1]);

    const vulnerable = buildDiagramData(items, { vulnerableOnly: true });
    expect(vulnerable.nodes.map((n) => n.item.name)).toEqual(['mkdirp', 'minimist']);
    expect(vulnerable.nodes.map((n) => n.isMatch)).toEqual([false, true]);
    expect(vulnerable.links.map((l) => l.id)).toEqual(['1->2']);

    const searched = buildDiagramData(items, { query: 'mkdirp', vulnerableOnly: false });
    expect(searched.nodes.map((n) => n.item.name)).toEqual(['mkdirp', 'minimist']);
    expect(searched.nodes.map((n) => n.isMatch)).toEqual([true, false]);
  });

  it('filters diagram data by name with optional outgoing dependencies', () => {
    const chain = [
      dependency({ id: 1, name: 'app-root', dependsOn: [2] }),
      dependency({ id: 2, name: 'mid-pkg', isDirect: false, dependsOn: [3] }),
      dependency({ id: 3, name: 'leaf-pkg', isDirect: false }),
      dependency({ id: 4, name: 'other-pkg' }),
    ];
    const base = buildDiagramData(chain, { vulnerableOnly: false });

    const matchesOnly = filterDiagramData(base, 'app', false);
    expect(matchesOnly.nodes.map((n) => n.item.name)).toEqual(['app-root']);
    expect(matchesOnly.links).toEqual([]);

    const withDeps = filterDiagramData(base, 'app', true);
    expect(withDeps.nodes.map((n) => n.item.name)).toEqual(['app-root', 'leaf-pkg', 'mid-pkg']);
    expect(withDeps.nodes.map((n) => n.isMatch)).toEqual([true, false, false]);
    expect(withDeps.links.map((l) => l.id)).toEqual(['1->2', '2->3']);
  });
});
