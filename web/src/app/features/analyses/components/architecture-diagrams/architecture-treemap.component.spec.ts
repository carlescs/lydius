import { afterEach, vi } from 'vitest';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TypeMetrics } from '../../models/architecture.model';
import { ArchitectureTreemapComponent, TreemapColorMetric } from './architecture-treemap.component';

const type = (name: string, efferentCoupling: number, lcom4: number): TypeMetrics => ({
  name,
  namespace: 'App.Core',
  filePath: `src/${name}.cs`,
  line: 1,
  language: 'csharp',
  kind: 'class',
  methodCount: 4,
  fieldCount: 1,
  afferentCoupling: 1,
  efferentCoupling,
  instability: 0.5,
  lcom4,
});

describe('ArchitectureTreemapComponent', () => {
  afterEach(() => vi.useRealTimers());

  beforeEach(() => {
    vi.useFakeTimers();
    if (typeof globalThis.ResizeObserver === 'undefined') {
      globalThis.ResizeObserver = class {
        observe(): void {}
        unobserve(): void {}
        disconnect(): void {}
      } as unknown as typeof ResizeObserver;
    }
    TestBed.configureTestingModule({ imports: [ArchitectureTreemapComponent] });
  });

  function render(colorBy: TreemapColorMetric): ComponentFixture<ArchitectureTreemapComponent> {
    const fixture = TestBed.createComponent(ArchitectureTreemapComponent);
    fixture.componentRef.setInput('types', [
      type('Small', 2, 1),
      type('Busy', 9, 1),
      type('Split', 2, 3),
    ]);
    fixture.componentRef.setInput('limits', [{ language: 'csharp', maxCoupling: 10, maxLcom4: 2 }]);
    fixture.componentRef.setInput('colorBy', colorBy);
    fixture.detectChanges();
    // Charts draw in an animation frame, which fake timers run.
    vi.advanceTimersByTime(50);
    fixture.detectChanges();
    return fixture;
  }

  function fills(fixture: ComponentFixture<ArchitectureTreemapComponent>): Record<string, string> {
    const el = fixture.nativeElement as HTMLElement;
    return Object.fromEntries(
      [...el.querySelectorAll('g.tm-leaf')].map((g) => [
        g.querySelector('text')?.textContent ?? '',
        g.querySelector('rect')?.getAttribute('fill') ?? '',
      ]),
    );
  }

  it("colours types against the project's limits and explains them in the legend", () => {
    const fixture = render('health');

    expect(fills(fixture)).toEqual({
      Small: 'var(--color-chart-within)',
      Busy: 'var(--color-chart-near)',
      Split: 'var(--color-chart-over)',
    });
    const legend = (fixture.nativeElement as HTMLElement).querySelector('[aria-label="Legend"]');
    expect(legend?.textContent).toContain('Ce ≥ 8');
    expect(legend?.textContent).toContain('Ce > 10 or LCOM4 > 2');
  });

  it('colours by one limit at a time', () => {
    const fixture = render('cohesion');

    expect(fills(fixture)['Busy']).toBe('var(--color-chart-within)');
    expect(fills(fixture)['Split']).toBe('var(--color-chart-over)');
  });
});
