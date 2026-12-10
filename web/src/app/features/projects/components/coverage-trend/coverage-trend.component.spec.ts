import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { analysisSummary, coverageTotals } from '../../../../testing/fixtures';
import { TrendPoint } from '../../models/project.model';
import { CoverageTrendComponent } from './coverage-trend.component';

describe('CoverageTrendComponent', () => {
  let fixture: ComponentFixture<CoverageTrendComponent>;
  let element: HTMLElement;

  const point = (id: string, day: number, linePercent: number | null): TrendPoint => ({
    analysis: analysisSummary({
      id,
      createdAt: `2026-11-${day}T10:00:00Z`,
      coverage: linePercent === null ? null : coverageTotals({ linePercent }),
    }),
    severities: [],
  });

  async function render(points: TrendPoint[], headingLevel: 2 | 3 = 2): Promise<void> {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    fixture = TestBed.createComponent(CoverageTrendComponent);
    fixture.componentRef.setInput('points', points);
    fixture.componentRef.setInput('subject', 'MR #42');
    fixture.componentRef.setInput('noun', 'runs');
    fixture.componentRef.setInput('headingLevel', headingLevel);
    await fixture.whenStable();
    element = fixture.nativeElement as HTMLElement;
  }

  it('charts the analyses that uploaded coverage, zoomed to their values', async () => {
    await render([point('a1', 20, 70), point('a2', 21, null), point('a3', 22, 78)], 3);

    expect(element.querySelector('h3')?.textContent).toBe('Coverage over time');
    expect(element.textContent).toContain('Line coverage of the last 2 runs of MR #42');
    expect([...element.querySelectorAll('tbody td')].map((c) => c.textContent?.trim())).toEqual([
      '70%',
      '78%',
    ]);
    const ticks = [...element.querySelectorAll('svg > text[text-anchor="end"]')].map((t) =>
      t.textContent?.trim(),
    );
    expect(ticks[0]).toBe('70%');
    expect(ticks.at(-1)).toBe('78%');
  });

  it('opens the analysis of a point', async () => {
    await render([point('a1', 20, 70), point('a3', 22, 78)]);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const svg = element.querySelector('svg')!;
    svg.dispatchEvent(new KeyboardEvent('keydown', { key: 'End' }));
    svg.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
    expect(navigate).toHaveBeenCalledWith(['/analyses', 'a3']);
  });

  it('shows nothing until two analyses uploaded coverage', async () => {
    await render([point('a1', 20, 70), point('a2', 21, null)]);
    expect(element.querySelector('app-line-chart')).toBeNull();
    expect(element.textContent?.trim()).toBe('');
  });
});
