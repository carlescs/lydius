import { TestBed } from '@angular/core/testing';
import { ComplexityBreakdown } from '../../models/finding.model';
import { ComplexityBreakdownComponent } from './complexity-breakdown.component';

describe('ComplexityBreakdownComponent', () => {
  const sample: ComplexityBreakdown = {
    complexity: 5,
    maximum: 2,
    points: [
      { kind: 'if', line: 12, column: 9 },
      { kind: '&&', line: 12, column: 16 },
      { kind: 'if', line: 15, column: 9 },
      { kind: '?:', line: 18, column: 20 },
    ],
  };

  function render(breakdown: ComplexityBreakdown = sample) {
    TestBed.configureTestingModule({ imports: [ComplexityBreakdownComponent] });
    const fixture = TestBed.createComponent(ComplexityBreakdownComponent);
    fixture.componentRef.setInput('breakdown', breakdown);
    fixture.detectChanges();
    return {
      fixture,
      component: fixture.componentInstance,
      element: fixture.nativeElement as HTMLElement,
    };
  }

  it('renders the complexity formula, cumulative step chart, maximum marker, and over-limit badge', () => {
    const { element } = render();

    expect(element.textContent).toContain('1 base path + 4 decision points = 5');
    expect(element.textContent).toContain('5 / 2 max');
    expect(
      element.querySelector('[data-testid="complexity-over-badge"]')?.textContent?.trim(),
    ).toBe('+3 over limit');
    expect(element.textContent).toContain('Max 2');
    expect(element.textContent).toContain('Maximum (2)');

    const chart = element.querySelector('[data-testid="complexity-chart"]')!;
    const stepPath = chart.querySelector('path.stroke-primary')?.getAttribute('d')!;
    expect(stepPath.match(/[MHV]/g)).toEqual(['M', 'H', 'V', 'H', 'V', 'H', 'V']);
    expect(chart.querySelector('path.stroke-danger')).toBeTruthy();
    expect(chart.textContent).toContain('Base');
    expect(chart.textContent).toContain('L12');
    expect(chart.textContent).toContain('L15');
    expect(chart.textContent).toContain('L18');
  });

  it('omits the over-limit badge and danger stroke when complexity does not exceed the maximum', () => {
    const { element } = render({
      complexity: 2,
      maximum: 2,
      points: [{ kind: 'if', line: 10, column: 5 }],
    });

    expect(element.querySelector('[data-testid="complexity-over-badge"]')).toBeNull();
    expect(element.querySelector('[data-testid="complexity-chart"] path.stroke-danger')).toBeNull();
  });

  it('dims non-matching chart stops when a construct legend pill is toggled', () => {
    const { fixture, component, element } = render();

    const buttons = [...element.querySelectorAll('[data-testid="complexity-legend"] button')];
    expect(
      buttons.map(
        (b) =>
          `${b.children[1].textContent?.trim()} ${b.querySelector('code')?.textContent?.trim()}`,
      ),
    ).toEqual(['+2 if', '+1 ?:', '+1 &&']);

    (buttons[0] as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(component.activeKind()).toBe('if');
    const dots = [
      ...element.querySelectorAll('[data-testid="complexity-chart"] circle[stroke-width="2"]'),
    ];
    // Stops: Base (dimmed), L12 (has if -> not dimmed), L15 (has if -> not dimmed), L18 (?: -> dimmed)
    expect(dots.map((d) => d.classList.contains('opacity-30'))).toEqual([true, false, false, true]);

    (buttons[0] as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(component.activeKind()).toBeNull();
  });

  it('emits selectLine when clicking or activating a chart stop or table line button', () => {
    const { fixture, component, element } = render();
    const selected: number[] = [];
    component.selectLine.subscribe((line) => selected.push(line));

    const line15 = element.querySelector('[data-testid="complexity-line-15"]')!;
    line15.dispatchEvent(new MouseEvent('click'));
    line15.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));

    const tableButton = element.querySelector(
      'details table tbody tr:nth-child(3) button',
    ) as HTMLButtonElement;
    tableButton.click();
    fixture.detectChanges();

    expect(selected).toEqual([15, 15, 12]);
  });

  it('shows a tooltip when navigating chart stops with arrow keys', () => {
    const { fixture, element } = render();
    const chart = element.querySelector('[data-testid="complexity-chart"]')!;

    chart.dispatchEvent(new KeyboardEvent('keydown', { key: 'Home' }));
    chart.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight' }));
    fixture.detectChanges();

    const tooltip = element.querySelector('.shadow-lg')!;
    expect(tooltip.textContent).toContain('Line 12');
    expect(tooltip.textContent).toContain('+2 (if, &&)');
    expect(tooltip.textContent).toContain('Sum: 3');
    expect(tooltip.textContent).toContain('+1 over max');
  });

  it('renders cognitive complexity with zero base, weighted increments, and occurrence counts', () => {
    const { fixture, element } = render({
      complexity: 7,
      maximum: 5,
      base: 0,
      calculation: 'Cognitive',
      points: [
        { kind: 'if', line: 10, column: 3, weight: 1 },
        { kind: 'for', line: 12, column: 5, weight: 2 },
        { kind: 'if', line: 14, column: 7, weight: 3 },
        { kind: '&&', line: 14, column: 16, weight: 1 },
      ],
    });

    expect(element.querySelector('#complexity-heading')?.textContent?.trim()).toBe(
      'Cognitive complexity calculation',
    );
    expect(element.textContent).toContain('4 increments (with nesting) = 7');

    const legend = element.querySelector('[data-testid="complexity-legend"]')!;
    expect(legend.textContent).not.toContain('base');
    const buttons = [...legend.querySelectorAll('button')];
    expect(
      buttons.map(
        (b) =>
          `${b.children[1].textContent?.trim()} ${b.querySelector('code')?.textContent?.trim()}`,
      ),
    ).toEqual(['+4 if', '+2 for', '+1 &&']);
    expect(buttons[0].textContent).toContain('(2×)');
    expect(buttons[1].textContent).toContain('(1×)');
    expect(buttons[2].textContent).not.toContain('(');

    const chart = element.querySelector('[data-testid="complexity-chart"]')!;
    expect(chart.textContent).toContain('Start');
    expect(chart.textContent).not.toContain('Base');

    chart.dispatchEvent(new KeyboardEvent('keydown', { key: 'Home' }));
    fixture.detectChanges();
    const tooltip = element.querySelector('.shadow-lg')!;
    expect(tooltip.textContent).toContain('0 base (method entry)');
    expect(tooltip.textContent).toContain('Sum: 0');

    const rows = [...element.querySelectorAll('details table tbody tr')];
    expect(rows).toHaveLength(4);
    expect(rows[0].textContent).not.toContain('Base path');
    expect(rows[2].textContent).toContain('+3');
    expect(rows[2].textContent).toContain('6');
  });
});
