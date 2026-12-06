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

  it('renders the complexity formula, maximum marker, and over-limit badge', () => {
    const { element } = render();

    expect(element.textContent).toContain('1 base path + 4 decision points = 5');
    expect(element.textContent).toContain('5 / 2 max');
    expect(
      element.querySelector('[data-testid="complexity-over-badge"]')?.textContent?.trim(),
    ).toBe('+3 over limit');
    expect(element.textContent).toContain('Max 2');
    expect(element.textContent).toContain('Maximum (2)');
    expect(element.textContent).toContain('Total independent paths: 5');
  });

  it('omits the over-limit badge when complexity does not exceed the maximum', () => {
    const { element } = render({
      complexity: 2,
      maximum: 2,
      points: [{ kind: 'if', line: 10, column: 5 }],
    });

    expect(element.querySelector('[data-testid="complexity-over-badge"]')).toBeNull();
    expect(element.textContent).not.toContain('Maximum (2)');
  });

  it('filters flow steps when a construct legend pill is toggled', () => {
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
    expect(
      element.querySelector('[data-testid="flow-step-1"]')?.classList.contains('opacity-30'),
    ).toBe(false);
    expect(
      element.querySelector('[data-testid="flow-step-2"]')?.classList.contains('opacity-30'),
    ).toBe(true);

    (buttons[0] as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(component.activeKind()).toBeNull();
  });

  it('emits selectLine when clicking or activating a flow step or table line button', () => {
    const { fixture, component, element } = render();
    const selected: number[] = [];
    component.selectLine.subscribe((line) => selected.push(line));

    const step3 = element.querySelector('[data-testid="flow-step-3"]')!;
    step3.dispatchEvent(new MouseEvent('click'));
    step3.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));

    const tableButton = element.querySelector(
      'details table tbody tr:nth-child(3) button',
    ) as HTMLButtonElement;
    tableButton.click();
    fixture.detectChanges();

    expect(selected).toEqual([15, 15, 12]);
  });
});
