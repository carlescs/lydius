import { ComponentFixture, TestBed } from '@angular/core/testing';
import { RuleParameterDefinition, RuleParameterValue } from '../../models/rule.model';
import { RuleParameterFieldComponent } from './rule-parameter-field.component';

describe('RuleParameterFieldComponent', () => {
  let fixture: ComponentFixture<RuleParameterFieldComponent>;
  let element: HTMLElement;
  let emitted: (RuleParameterValue | null)[];

  function definition(overrides: Partial<RuleParameterDefinition>): RuleParameterDefinition {
    return {
      name: 'p',
      type: 'Integer',
      label: 'Limit',
      description: 'How many.',
      default: null,
      minimum: null,
      maximum: null,
      options: null,
      ...overrides,
    };
  }

  async function render(
    parameter: RuleParameterDefinition,
    value: RuleParameterValue | null,
  ): Promise<void> {
    TestBed.configureTestingModule({ imports: [RuleParameterFieldComponent] });
    fixture = TestBed.createComponent(RuleParameterFieldComponent);
    fixture.componentRef.setInput('ruleId', 'test/rule');
    fixture.componentRef.setInput('parameter', parameter);
    fixture.componentRef.setInput('value', value);
    emitted = [];
    fixture.componentInstance.valueChange.subscribe((v) => emitted.push(v));
    element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  }

  function control<T extends HTMLElement>(): T {
    return element.querySelector<T>('[data-param="test/rule:p"]')!;
  }

  it('builds a number field with the range for integers', async () => {
    await render(definition({ default: 15, minimum: 1, maximum: 1000 }), 20);
    const input = control<HTMLInputElement>();

    expect([input.type, input.min, input.max, input.step, input.value]).toEqual([
      'number',
      '1',
      '1000',
      '1',
      '20',
    ]);
    expect(element.querySelector('label')?.textContent).toContain('Limit');
    expect(element.textContent).toContain('How many.');

    input.value = '30';
    input.dispatchEvent(new Event('input'));
    input.value = '';
    input.dispatchEvent(new Event('input'));
    expect(emitted).toEqual([30, null]);
  });

  it('allows fractions for numbers and explains range errors', async () => {
    await render(definition({ type: 'Number', minimum: 0, maximum: 1 }), 1.5);

    expect(control<HTMLInputElement>().step).toBe('any');
    expect(element.querySelector('.field-error')?.textContent).toContain('from 0 to 1');
  });

  it('builds a checkbox for booleans', async () => {
    await render(definition({ type: 'Boolean', default: false }), true);
    const input = control<HTMLInputElement>();

    expect([input.type, input.checked]).toEqual(['checkbox', true]);
    input.click();
    expect(emitted).toEqual([false]);
  });

  it('builds a text field for strings', async () => {
    await render(definition({ type: 'String', default: 'x' }), 'abc');
    const input = control<HTMLInputElement>();

    expect([input.type, input.value]).toEqual(['text', 'abc']);
    input.value = 'abcd';
    input.dispatchEvent(new Event('input'));
    expect(emitted).toEqual(['abcd']);
  });

  it('builds a list for choices', async () => {
    await render(definition({ type: 'Choice', default: 'low', options: ['low', 'high'] }), 'high');
    const select = control<HTMLSelectElement>();

    expect([...select.options].map((o) => o.value)).toEqual(['low', 'high']);
    expect(select.value).toBe('high');
    select.value = 'low';
    select.dispatchEvent(new Event('change'));
    expect(emitted).toEqual(['low']);
  });

  it('offers to go back to the default only when the value differs', async () => {
    await render(definition({ default: 15 }), 20);

    const reset = element.querySelector<HTMLButtonElement>('[data-reset="test/rule:p"]')!;
    expect(reset.textContent).toContain('Reset to 15');
    reset.click();
    expect(emitted).toEqual([15]);

    fixture.componentRef.setInput('value', 15);
    await fixture.whenStable();
    expect(element.querySelector('[data-reset]')).toBeNull();
  });
});
