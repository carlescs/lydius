import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { ChartSeries, ColumnDatum } from '../../../models/chart.model';
import { ColumnChartComponent } from './column-chart.component';

describe('ColumnChartComponent', () => {
  const series: ChartSeries[] = [
    { key: 'failed', label: 'Failed', fill: 'fill-danger', swatch: 'bg-danger' },
    { key: 'passed', label: 'Passed', fill: 'fill-success', swatch: 'bg-success' },
  ];
  const data: ColumnDatum[] = [
    { key: 'd1', label: 'Dec 1', title: 'Monday', values: { failed: 1, passed: 3 } },
    { key: 'd2', label: 'Dec 2', title: 'Tuesday', values: { passed: 2 }, link: ['/x', 'd2'] },
    { key: 'd3', label: 'Dec 3', title: 'Wednesday', values: {} },
  ];

  let fixture: ComponentFixture<ColumnChartComponent>;
  let element: HTMLElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    fixture = TestBed.createComponent(ColumnChartComponent);
    fixture.componentRef.setInput('series', series);
    fixture.componentRef.setInput('data', data);
    fixture.componentRef.setInput('label', 'Scans per day');
    fixture.componentRef.setInput('categoryLabel', 'Day');
    await fixture.whenStable();
    element = fixture.nativeElement as HTMLElement;
  });

  it('stacks one mark per non-zero value, with a legend and axis ticks', () => {
    expect(element.querySelectorAll('svg path')).toHaveLength(3);
    expect([...element.querySelectorAll('ul li')].map((li) => li.textContent?.trim())).toEqual([
      'Failed',
      'Passed',
    ]);
    const ticks = [...element.querySelectorAll('svg text.tabular-nums')].map((t) =>
      t.textContent?.trim(),
    );
    expect(ticks).toEqual(['0', '1', '2', '3', '4']);
  });

  it('lists every value in the table view', () => {
    const rows = [...element.querySelectorAll('tbody tr')].map((r) =>
      [...r.children].map((c) => c.textContent?.trim()),
    );
    expect(rows).toEqual([
      ['Monday', '1', '3', '4'],
      ['Tuesday', '0', '2', '2'],
      ['Wednesday', '0', '0', '0'],
    ]);
  });

  it('shows a tooltip for the column chosen with the keyboard and opens its link', async () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const svg = element.querySelector('svg')!;

    svg.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight' }));
    await fixture.whenStable();
    expect(element.querySelector('.shadow-lg')?.textContent).toContain('Monday');

    svg.dispatchEvent(new KeyboardEvent('keydown', { key: 'End' }));
    svg.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowLeft' }));
    await fixture.whenStable();
    const tooltip = element.querySelector('.shadow-lg')!;
    expect(tooltip.textContent).toContain('Tuesday');
    const rows = [...tooltip.querySelectorAll('li')].map((li) =>
      [...li.querySelectorAll('span')].map((span) => span.textContent?.trim()).join(' '),
    );
    expect(rows).toEqual([' 0 Failed', ' 2 Passed']);

    svg.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
    expect(navigate).toHaveBeenCalledWith(['/x', 'd2']);

    svg.dispatchEvent(new FocusEvent('blur'));
    await fixture.whenStable();
    expect(element.querySelector('.shadow-lg')).toBeNull();
  });

  it('names the chart and its range for screen readers', () => {
    expect(element.querySelector('svg')?.getAttribute('aria-label')).toBe(
      'Scans per day: 3 columns, from Monday to Wednesday. The table below lists every value.',
    );
  });
});
