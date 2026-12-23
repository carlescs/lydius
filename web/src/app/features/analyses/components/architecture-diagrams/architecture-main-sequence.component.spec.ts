import { afterEach, vi } from 'vitest';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ModuleMetrics } from '../../models/architecture.model';
import { ArchitectureMainSequenceComponent } from './architecture-main-sequence.component';

const module = (overrides: Partial<ModuleMetrics> & { name: string }): ModuleMetrics => ({
  language: 'csharp',
  typeCount: 4,
  abstractTypeCount: 0,
  afferentCoupling: 1,
  efferentCoupling: 1,
  instability: 0.5,
  abstractness: 0.5,
  distance: 0,
  ...overrides,
});

describe('ArchitectureMainSequenceComponent', () => {
  const modules: ModuleMetrics[] = [
    module({ name: 'App.Core', instability: 0.1, abstractness: 0.1, distance: 0.8 }),
    module({ name: 'App.Api', instability: 1, abstractness: 0, distance: 0 }),
    module({ name: 'app/web', language: 'typescript', instability: 0.9, distance: 0.4 }),
    module({ name: 'App.Unused', afferentCoupling: 0, efferentCoupling: 0, distance: 1 }),
  ];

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
    TestBed.configureTestingModule({ imports: [ArchitectureMainSequenceComponent] });
  });

  function render(
    selectedId: string | null = null,
  ): ComponentFixture<ArchitectureMainSequenceComponent> {
    const fixture = TestBed.createComponent(ArchitectureMainSequenceComponent);
    fixture.componentRef.setInput('modules', modules);
    fixture.componentRef.setInput('cycles', [
      { language: 'csharp', members: ['App.Api', 'App.Core'] },
    ]);
    fixture.componentRef.setInput('selectedId', selectedId);
    fixture.detectChanges();
    // Charts draw in an animation frame, which fake timers run.
    vi.advanceTimersByTime(50);
    fixture.detectChanges();
    return fixture;
  }

  it('plots coupled modules by language, labels the outliers and rings cycle members', () => {
    const fixture = render();
    const el = fixture.nativeElement as HTMLElement;

    expect(el.querySelectorAll('circle.ms-bubble')).toHaveLength(3);
    expect(el.querySelectorAll('circle.ms-ring')).toHaveLength(2);
    const labels = [...el.querySelectorAll('text.ms-label')].map((t) => t.textContent);
    expect(labels).toEqual(['App.Core', 'app/web']);
    expect(el.textContent).toContain('C#');
    expect(el.textContent).toContain('TypeScript / JS');
    expect(el.textContent).toContain('1 module with no coupling not shown');
  });

  it('selects a module on click and offers to show it in the dependency graph', () => {
    const fixture = render();
    const selected: (string | null)[] = [];
    fixture.componentInstance.selectedIdChange.subscribe((id) => selected.push(id));
    const el = fixture.nativeElement as HTMLElement;

    el.querySelector('circle.ms-bubble')?.dispatchEvent(new MouseEvent('click'));
    expect(selected).toEqual(['App.Core']);

    fixture.componentRef.setInput('selectedId', 'App.Core');
    fixture.detectChanges();
    const shown: string[] = [];
    fixture.componentInstance.showInGraph.subscribe((id) => shown.push(id));

    expect(el.textContent).toContain('Far from the main sequence');
    expect(el.textContent).toContain('zone of pain');
    expect(el.textContent).toContain('In dependency cycle 1');
    [...el.querySelectorAll('button')]
      .find((b) => b.textContent?.trim() === 'Show in the dependency graph')
      ?.click();
    expect(shown).toEqual(['App.Core']);
  });
});
