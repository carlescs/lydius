import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { analysisSummary } from '../../../../testing/fixtures';
import { ProjectHealth } from '../../models/overview.model';
import { ProjectHealthPanelComponent } from './project-health-panel.component';

describe('ProjectHealthPanelComponent', () => {
  const project = (
    i: number,
    severities: ProjectHealth['severities'] = [],
    advisorySeverities: ProjectHealth['severities'] = [],
  ): ProjectHealth => ({
    id: `p${i}`,
    name: `project ${i}`,
    latestMainAnalysis: analysisSummary({ id: `a${i}` }),
    severities,
    advisorySeverities,
  });

  function render(projects: readonly ProjectHealth[]) {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(ProjectHealthPanelComponent);
    fixture.componentRef.setInput('projects', projects);
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    const rows = () =>
      [...element.querySelectorAll('li[role=row]')].map((r) => {
        const walker = document.createTreeWalker(r, NodeFilter.SHOW_TEXT);
        const words: string[] = [];
        while (walker.nextNode()) words.push(walker.currentNode.textContent!.trim());
        return words.filter(Boolean).join(' ');
      });
    const names = () =>
      [...element.querySelectorAll('li[role=row]')].map((r) => r.querySelector('a')!.textContent);
    return { fixture, element, rows, names };
  }

  it('shows the code issues and advisories of each project side by side', () => {
    const { element, rows } = render([
      {
        ...project(
          1,
          [
            { severity: 'Critical', count: 1 },
            { severity: 'High', count: 2 },
            { severity: 'Low', count: 4 },
          ],
          [{ severity: 'Medium', count: 3 }],
        ),
        latestMainAnalysis: analysisSummary({ id: 'a1', gate: 'Failed' }),
      },
      project(2),
      { ...project(3), latestMainAnalysis: null },
    ]);

    expect(rows()).toEqual([
      'project 1 , quality gate Failing Code issues 7 1 critical · 2 high Dependency advisories 3 3 medium',
      'project 2 Code issues 0 Nothing open Dependency advisories 0 Nothing open',
      'project 3 not analyzed Code issues – Not analyzed Dependency advisories – Not analyzed',
    ]);
    // Only the figures with nothing open get a check mark.
    const checks = [...element.querySelectorAll('li[role=row]')].map(
      (r) => r.querySelectorAll('app-icon[name="check"]').length,
    );
    expect(checks).toEqual([0, 2, 0]);
    const links = [...element.querySelectorAll('li[role=row]:first-child a')].map((a) =>
      a.getAttribute('href'),
    );
    expect(links).toEqual(['/projects/p1', '/projects/p1/issues', '/projects/p1/dependencies']);
    const tone = element.querySelector<HTMLElement>('li a[href$="/issues"]')!.style;
    expect(tone.getPropertyValue('--stat-tone')).toBe('var(--color-severity-critical)');
    expect(
      element.querySelector('app-segmented-bar [role=img]')?.getAttribute('aria-label'),
    ).toContain('Code issues of project 1 by severity');
  });

  it('sorts by code issues, advisories or name', () => {
    const { fixture, element, names } = render([
      project(1, [{ severity: 'High', count: 1 }]),
      project(2, [{ severity: 'Critical', count: 3 }], [{ severity: 'Low', count: 9 }]),
      project(3, [], [{ severity: 'Critical', count: 2 }]),
    ]);
    const sortBy = (label: string) => {
      [...element.querySelectorAll<HTMLButtonElement>('button[aria-pressed]')]
        .find((b) => b.textContent!.trim() === label)!
        .click();
      fixture.detectChanges();
    };

    expect(names()).toEqual(['project 2', 'project 1', 'project 3']);
    sortBy('Advisories');
    expect(names()).toEqual(['project 3', 'project 2', 'project 1']);
    sortBy('Name');
    expect(names()).toEqual(['project 1', 'project 2', 'project 3']);
  });

  it('pages five projects at a time', () => {
    const { fixture, element, rows, names } = render(
      Array.from({ length: 11 }, (_, i) => project(i + 1)),
    );
    const click = (label: string) => {
      element.querySelector<HTMLButtonElement>(`[aria-label="${label}"]`)!.click();
      fixture.detectChanges();
    };
    expect(rows().length).toBe(5);
    click('Next page');
    expect(names()).toEqual(['project 4', 'project 5', 'project 6', 'project 7', 'project 8']);
    click('Page 3 of 3');
    expect(names()).toEqual(['project 9']);
    expect(element.querySelectorAll('li[aria-hidden=true]').length).toBe(4);

    // Fewer projects: back to the last page that exists.
    fixture.componentRef.setInput('projects', [project(1)]);
    fixture.detectChanges();
    expect(names()).toEqual(['project 1']);
    expect(element.querySelector('app-dot-pager button')).toBeNull();
  });

  it('turns the page with a swipe', () => {
    const { fixture, element, names } = render(Array.from({ length: 6 }, (_, i) => project(i + 1)));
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
    expect(names().length).toBe(1);
  });
});
