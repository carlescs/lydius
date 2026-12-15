import {
  cycleMembership,
  isCycleEdge,
  limitsFor,
  moduleHealth,
  nearCoupling,
  shortModuleName,
  typeHealth,
} from './architecture-health';
import { ModuleMetrics, TypeMetrics } from './architecture.model';

const type = (efferentCoupling: number, lcom4: number): TypeMetrics => ({
  name: 'T',
  namespace: 'App',
  filePath: 'src/T.cs',
  line: 1,
  language: 'csharp',
  kind: 'class',
  methodCount: 2,
  fieldCount: 1,
  afferentCoupling: 0,
  efferentCoupling,
  instability: 1,
  lcom4,
});

const module = (distance: number, afferentCoupling = 1, efferentCoupling = 1): ModuleMetrics => ({
  name: 'App',
  language: 'csharp',
  typeCount: 1,
  abstractTypeCount: 0,
  afferentCoupling,
  efferentCoupling,
  instability: 0.5,
  abstractness: 0,
  distance,
});

describe('architecture health', () => {
  const limits = { language: 'csharp', maxCoupling: 20, maxLcom4: 1 };

  it("holds types to the project's maximums", () => {
    expect(nearCoupling(20)).toBe(16);
    expect(typeHealth(type(15, 1), limits)).toBe('within');
    expect(typeHealth(type(16, 1), limits)).toBe('near');
    expect(typeHealth(type(20, 1), limits)).toBe('near');
    expect(typeHealth(type(21, 1), limits)).toBe('over');
    expect(typeHealth(type(3, 2), limits)).toBe('over');
  });

  it("falls back to the rules' defaults for a language without limits", () => {
    expect(limitsFor([limits], 'typescript')).toEqual({
      language: 'typescript',
      maxCoupling: 25,
      maxLcom4: 1,
    });
  });

  it('judges modules by distance, and leaves modules with no coupling alone', () => {
    expect(moduleHealth(module(0.2))).toBe('within');
    expect(moduleHealth(module(0.35))).toBe('near');
    expect(moduleHealth(module(0.6))).toBe('over');
    expect(moduleHealth(module(1, 0, 0))).toBe('within');
  });

  it('numbers cycles and finds the edges inside one', () => {
    const membership = cycleMembership([
      { language: 'csharp', members: ['A', 'B'] },
      { language: 'csharp', members: ['C', 'D'] },
    ]);

    expect(membership.get('csharp:D')).toBe(2);
    expect(
      isCycleEdge({ source: 'A', target: 'B', language: 'csharp', weight: 1 }, membership),
    ).toBe(true);
    expect(
      isCycleEdge({ source: 'B', target: 'C', language: 'csharp', weight: 1 }, membership),
    ).toBe(false);
    expect(
      isCycleEdge({ source: 'A', target: 'B', language: 'typescript', weight: 1 }, membership),
    ).toBe(false);
  });

  it('shortens module names with their own separator', () => {
    expect(shortModuleName('Company.Product.Api', 3)).toBe('Company.Product.Api');
    expect(shortModuleName('Company.Product.App.Api', 2)).toBe('…App.Api');
    expect(shortModuleName('src/app/features/orders', 2)).toBe('…features/orders');
  });
});
