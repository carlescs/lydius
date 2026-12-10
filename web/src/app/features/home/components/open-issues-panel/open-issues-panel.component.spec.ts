import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { analysisSummary } from '../../../../testing/fixtures';
import { ProjectHealth } from '../../models/overview.model';
import { OpenIssuesPanelComponent } from './open-issues-panel.component';

describe('OpenIssuesPanelComponent', () => {
  const project = (i: number, severities: ProjectHealth['severities'] = []): ProjectHealth => ({
    id: `p${i}`,
    name: `project ${i}`,
    latestMainAnalysis: analysisSummary({ id: `a${i}` }),
    severities,
  });

  function render(projects: readonly ProjectHealth[]) {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(OpenIssuesPanelComponent);
    fixture.componentRef.setInput('projects', projects);
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    const tiles = () =>
      [...element.querySelectorAll('.stat-tile')].map((t) =>
        [...t.children]
          .map((c) => c.textContent!.replace(/\s+/g, ' ').trim())
          .filter(Boolean)
          .join(' '),
      );
    return { fixture, element, tiles };
  }

  it('counts the dependency advisories instead of the code issues', () => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(OpenIssuesPanelComponent);
    fixture.componentRef.setInput('projects', [
      {
        ...project(1, [{ severity: 'Low', count: 5 }]),
        advisorySeverities: [
          { severity: 'Critical', count: 1 },
          { severity: 'High', count: 2 },
        ],
      },
      project(2, [{ severity: 'High', count: 3 }]),
    ]);
    fixture.componentRef.setInput('category', 'advisories');
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;

    const tiles = [...element.querySelectorAll('.stat-tile')].map((t) =>
      t.textContent!.replace(/\s+/g, ' ').trim(),
    );
    expect(tiles).toEqual([
      'project 1 3 open dependency advisories1 critical · 2 high',
      'project 2 0 open dependency advisories✓ Nothing open',
    ]);
    expect(element.querySelector('ul')?.getAttribute('aria-label')).toBe(
      'Dependency advisories by project',
    );
  });

  it('shows the open issues of each project, coloured by the most severe', () => {
    const { element, tiles } = render([
      {
        ...project(1, [
          { severity: 'Critical', count: 1 },
          { severity: 'High', count: 2 },
          { severity: 'Low', count: 4 },
        ]),
        latestMainAnalysis: analysisSummary({ id: 'a1', gate: 'Failed' }),
      },
      project(2),
      { ...project(3), latestMainAnalysis: null },
    ]);

    expect(tiles()).toEqual([
      'project 1✕, quality gate failed 7 open issues 1 critical · 2 high',
      'project 2 0 open issues ✓ Nothing open',
      'project 3 – open issues Not analyzed yet',
    ]);
    const tones = [...element.querySelectorAll<HTMLElement>('.stat-tile')].map((t) =>
      t.style.getPropertyValue('--stat-tone'),
    );
    expect(tones).toEqual([
      'var(--color-severity-critical)',
      'var(--color-success)',
      'var(--color-fg-muted)',
    ]);
    expect(element.querySelector('.stat-tile')?.getAttribute('href')).toBe('/projects/p1');
    expect(element.querySelector('app-dot-pager button')).toBeNull();
  });

  it('pages eight tiles at a time', () => {
    const { fixture, element, tiles } = render(
      Array.from({ length: 11 }, (_, i) => project(i + 1)),
    );

    expect(tiles().length).toBe(8);
    expect(element.querySelector('ul')?.getAttribute('aria-label')).toBe(
      'Open issues by project, page 1 of 2',
    );
    element.querySelector<HTMLButtonElement>('[aria-label="Next page"]')!.click();
    fixture.detectChanges();
    expect(tiles().map((t) => t.split(' 0 ')[0])).toEqual([
      'project 9',
      'project 10',
      'project 11',
    ]);
    expect(element.querySelectorAll('li[aria-hidden=true]').length).toBe(5);

    // Fewer projects: back to the last page that exists.
    fixture.componentRef.setInput('projects', [project(1)]);
    fixture.detectChanges();
    expect(tiles()).toEqual(['project 1 0 open issues ✓ Nothing open']);
  });

  it('turns the page with a swipe', () => {
    const { fixture, element, tiles } = render(Array.from({ length: 9 }, (_, i) => project(i + 1)));
    const area = element.querySelector('.touch-pan-y')!;
    const touch = (type: string, x: number) => {
      const event = new Event(type) as Event & Record<string, unknown>;
      const point = [{ clientX: x }];
      Object.assign(event, { touches: type === 'touchstart' ? point : [], changedTouches: point });
      area.dispatchEvent(event);
    };

    touch('touchstart', 200);
    touch('touchend', 100);
    fixture.detectChanges();
    expect(tiles()).toEqual(['project 9 0 open issues ✓ Nothing open']);
  });
});
