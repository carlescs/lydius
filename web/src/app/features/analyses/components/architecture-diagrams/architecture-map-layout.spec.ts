import { ModuleMetrics, TypeMetrics } from '../../models/architecture.model';
import { buildArchitectureMapLayout } from './architecture-map-layout';

function mod(name: string, overrides: Partial<ModuleMetrics> = {}): ModuleMetrics {
  return {
    name,
    language: 'csharp',
    typeCount: 2,
    abstractTypeCount: 0,
    afferentCoupling: 0,
    efferentCoupling: 0,
    instability: 0,
    abstractness: 0,
    distance: 0,
    ...overrides,
  };
}

function typ(namespace: string, name: string, overrides: Partial<TypeMetrics> = {}): TypeMetrics {
  return {
    name,
    namespace,
    filePath: `src/${namespace}/${name}.cs`,
    line: 1,
    language: 'csharp',
    kind: 'class',
    methodCount: 3,
    fieldCount: 1,
    afferentCoupling: 0,
    efferentCoupling: 0,
    instability: 0,
    lcom4: 1,
    ...overrides,
  };
}

describe('buildArchitectureMapLayout', () => {
  it('places dependencies left-to-right from orchestrators to foundational sinks', () => {
    const layout = buildArchitectureMapLayout({
      granularity: 'modules',
      modules: [mod('App.Core'), mod('App.Services'), mod('App.Api')],
      types: [],
      moduleEdges: [
        { source: 'App.Api', target: 'App.Services', language: 'csharp', weight: 2 },
        { source: 'App.Services', target: 'App.Core', language: 'csharp', weight: 3 },
      ],
      typeEdges: [],
      moduleCycles: [],
      typeCycles: [],
      limits: [],
    });

    const api = layout.nodeById.get('App.Api')!;
    const services = layout.nodeById.get('App.Services')!;
    const core = layout.nodeById.get('App.Core')!;

    expect(api.column).toBe(0);
    expect(services.column).toBe(1);
    expect(core.column).toBe(2);
    expect(api.rect.x).toBeLessThan(services.rect.x);
    expect(services.rect.x).toBeLessThan(core.rect.x);
  });

  it('groups nested namespaces into containers and compacts single-child chains', () => {
    const layout = buildArchitectureMapLayout({
      granularity: 'modules',
      modules: [mod('My.App.Api.Users'), mod('My.App.Api.Orders'), mod('My.App.Core.Domain')],
      types: [],
      moduleEdges: [
        { source: 'My.App.Api.Users', target: 'My.App.Core.Domain', language: 'csharp', weight: 1 },
        {
          source: 'My.App.Api.Orders',
          target: 'My.App.Core.Domain',
          language: 'csharp',
          weight: 1,
        },
      ],
      typeEdges: [],
      moduleCycles: [],
      typeCycles: [],
      limits: [],
    });

    // Single-child chain My -> App is compacted into My.App, which holds Api and Core
    const appContainer = layout.containers.find((c) => c.label === 'My.App');
    const apiContainer = layout.containers.find((c) => c.label === 'Api');
    expect(appContainer).toBeTruthy();
    expect(apiContainer).toBeTruthy();

    const users = layout.nodeById.get('My.App.Api.Users')!;
    const orders = layout.nodeById.get('My.App.Api.Orders')!;
    expect(users.column).toBe(orders.column);
    expect(users.rect.x).toBe(orders.rect.x);
    expect(users.rect.y).not.toBe(orders.rect.y);
  });

  it('handles dependency cycles and supports cyclesOnly filtering', () => {
    const layout = buildArchitectureMapLayout({
      granularity: 'modules',
      modules: [mod('App.A'), mod('App.B'), mod('App.Clean')],
      types: [],
      moduleEdges: [
        { source: 'App.A', target: 'App.B', language: 'csharp', weight: 1 },
        { source: 'App.B', target: 'App.A', language: 'csharp', weight: 1 },
      ],
      typeEdges: [],
      moduleCycles: [{ language: 'csharp', members: ['App.A', 'App.B'] }],
      typeCycles: [],
      limits: [],
      cyclesOnly: true,
    });

    expect(layout.leaves.map((l) => l.id).sort()).toEqual(['App.A', 'App.B']);
    expect(layout.nodeById.get('App.A')?.cycle).toBe(1);
    expect(layout.nodeById.get('App.B')?.cycle).toBe(1);
    expect(layout.edges.every((e) => e.inCycle)).toBe(true);
  });

  it('lays out types inside their namespace containers using project limits', () => {
    const layout = buildArchitectureMapLayout({
      granularity: 'types',
      modules: [],
      types: [
        typ('App.Api', 'Controller', { efferentCoupling: 30 }),
        typ('App.Core', 'Repository', { lcom4: 1 }),
      ],
      moduleEdges: [],
      typeEdges: [
        {
          source: 'App.Api::Controller',
          target: 'App.Core::Repository',
          language: 'csharp',
          weight: 1,
        },
      ],
      moduleCycles: [],
      typeCycles: [],
      limits: [{ language: 'csharp', maxCoupling: 25, maxLcom4: 1 }],
    });

    const controller = layout.nodeById.get('App.Api::Controller')!;
    const repo = layout.nodeById.get('App.Core::Repository')!;
    expect(controller.health).toBe('over');
    expect(repo.health).toBe('within');
    expect(controller.rect.x).toBeLessThan(repo.rect.x);
  });
});
