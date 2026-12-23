import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { LineDatum } from '../../../models/chart.model';
import { LineChartComponent } from './line-chart.component';

describe('LineChartComponent', () => {
  const data: LineDatum[] = [
    { key: 'd1', label: 'Dec 1', title: 'Monday', value: 4 },
    { key: 'd2', label: 'Dec 2', title: 'Tuesday', value: 9 },
    { key: 'd3', label: 'Dec 3', title: 'Wednesday', value: 6 },
  ];

  let fixture: ComponentFixture<LineChartComponent>;
  let element: HTMLElement;

  beforeEach(async () => {
    fixture = TestBed.createComponent(LineChartComponent);
    fixture.componentRef.setInput('data', data);
    fixture.componentRef.setInput('label', 'Open issues');
    fixture.componentRef.setInput('valueLabel', 'open issues');
    await fixture.whenStable();
    element = fixture.nativeElement as HTMLElement;
  });

  it('draws the line and labels its latest value', () => {
    const line = element.querySelector('path.stroke-primary')!.getAttribute('d')!;
    expect(line.match(/[ML]/g)).toEqual(['M', 'L', 'L']);
    expect(element.querySelector('text.font-semibold')?.textContent?.trim()).toBe('6');
    expect(element.querySelector('svg')?.getAttribute('aria-label')).toBe(
      'Open issues: 6 open issues on Wednesday, 4 on Monday. The table below lists every value.',
    );
  });

  it('moves a crosshair tooltip with the arrow keys', async () => {
    const svg = element.querySelector('svg')!;
    svg.dispatchEvent(new KeyboardEvent('keydown', { key: 'Home' }));
    svg.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight' }));
    await fixture.whenStable();

    const tooltip = element.querySelector('.shadow-lg')!;
    expect([...tooltip.querySelectorAll('p')].map((p) => p.textContent?.trim())).toEqual([
      'Tuesday',
      '9 open issues',
    ]);
    expect(element.querySelectorAll('svg circle')).toHaveLength(2);
  });

  it('lists every value in the table view', () => {
    const rows = [...element.querySelectorAll('tbody tr')].map((r) =>
      [...r.children].map((c) => c.textContent?.trim()),
    );
    expect(rows).toEqual([
      ['Monday', '4'],
      ['Tuesday', '9'],
      ['Wednesday', '6'],
    ]);
  });

  it('formats values and reaches the given maximum', async () => {
    fixture.componentRef.setInput('format', (v: number) => `${v}%`);
    fixture.componentRef.setInput('max', 100);
    await fixture.whenStable();

    const ticks = [...element.querySelectorAll('svg > text[text-anchor="end"]')].map((t) =>
      t.textContent?.trim(),
    );
    expect(ticks).toEqual(['0%', '25%', '50%', '75%', '100%']);
    expect(element.querySelector('text.font-semibold')?.textContent?.trim()).toBe('6%');
    expect([...element.querySelectorAll('tbody td')].map((c) => c.textContent?.trim())).toEqual([
      '4%',
      '9%',
      '6%',
    ]);
  });

  it('shows a note and opens the link of the active point', async () => {
    fixture.componentRef.setInput(
      'data',
      data.map((d) => ({ ...d, note: `note ${d.key}`, link: ['/analyses', d.key] })),
    );
    await fixture.whenStable();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    const svg = element.querySelector('svg')!;
    svg.dispatchEvent(new KeyboardEvent('keydown', { key: 'Home' }));
    await fixture.whenStable();
    expect(element.querySelector('.shadow-lg')?.textContent).toContain('note d1');

    svg.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
    expect(navigate).toHaveBeenCalledWith(['/analyses', 'd1']);
  });

  it('zooms the axis to the values, and switches to the full axis on a click', async () => {
    fixture.componentRef.setInput('format', (v: number) => `${v}%`);
    fixture.componentRef.setInput('max', 100);
    fixture.componentRef.setInput('zoomable', true);
    await fixture.whenStable();
    const ticks = () =>
      [...element.querySelectorAll('svg > text[text-anchor="end"]')].map((t) =>
        t.textContent?.trim(),
      );

    expect(ticks()).toEqual(['4%', '6%', '8%', '10%']);
    const button = element.querySelector<HTMLButtonElement>('button[aria-pressed]')!;
    expect(button.getAttribute('aria-pressed')).toBe('true');
    expect(element.querySelector('path.fill-primary\\/10')).toBeNull();

    button.click();
    await fixture.whenStable();
    expect(ticks()).toEqual(['0%', '25%', '50%', '75%', '100%']);
    expect(button.getAttribute('aria-pressed')).toBe('false');
    expect(element.querySelector('path.fill-primary\\/10')).not.toBeNull();
  });
});
