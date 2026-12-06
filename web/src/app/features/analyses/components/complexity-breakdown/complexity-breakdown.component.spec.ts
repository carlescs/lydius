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
});
