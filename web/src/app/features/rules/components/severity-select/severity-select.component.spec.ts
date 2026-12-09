import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Severity } from '../../../../models/analysis.model';
import { SeveritySelectComponent } from './severity-select.component';

describe('SeveritySelectComponent', () => {
  let fixture: ComponentFixture<SeveritySelectComponent>;
  let emitted: (Severity | null)[];
  let trigger: HTMLButtonElement;

  beforeEach(() => {
    fixture = TestBed.createComponent(SeveritySelectComponent);
    fixture.componentRef.setInput('ruleId', 'csharp/weak-hash');
    fixture.componentRef.setInput('ruleName', 'Weak hash');
    fixture.componentRef.setInput('fallback', 'Medium');
    emitted = [];
    fixture.componentInstance.valueChange.subscribe((v) => emitted.push(v));
    fixture.detectChanges();
    trigger = (fixture.nativeElement as HTMLElement).querySelector('button')!;
  });

  afterEach(() => fixture.destroy());

  function options(): HTMLElement[] {
    return [...document.querySelectorAll<HTMLElement>('[role=option]')];
  }

  function key(name: string): void {
    trigger.dispatchEvent(new KeyboardEvent('keydown', { key: name, bubbles: true }));
    fixture.detectChanges();
  }

  function badgeClasses(element: Element): string {
    return element.querySelector('app-severity-badge span')!.className;
  }

  it('shows the fallback in its colour while there is no override', () => {
    expect(trigger.getAttribute('role')).toBe('combobox');
    expect(trigger.textContent).toContain('Medium');
    expect(trigger.textContent).toContain('Default');
    expect(badgeClasses(trigger)).toContain('bg-severity-medium');
    expect(trigger.getAttribute('aria-expanded')).toBe('false');
    const label = document.getElementById(trigger.getAttribute('aria-labelledby')!.split(' ')[0]);
    expect(label?.textContent).toContain('Severity of Weak hash');
  });

  it('shows the override in its colour', () => {
    fixture.componentRef.setInput('value', 'Critical');
    fixture.detectChanges();

    expect(trigger.textContent).toContain('Critical');
    expect(trigger.textContent).not.toContain('Default');
    expect(badgeClasses(trigger)).toContain('bg-severity-critical');
  });

  it('lists every severity in its colour, the fallback first', () => {
    trigger.click();
    fixture.detectChanges();

    expect(trigger.getAttribute('aria-expanded')).toBe('true');
    const list = options();
    expect(list.map((o) => o.textContent?.replace(/\s+/g, ''))).toEqual([
      'MediumDefault',
      'Critical',
      'High',
      'Medium',
      'Low',
      'Info',
    ]);
    expect(list.map((o) => badgeClasses(o).match(/bg-severity-\w+/)?.[0])).toEqual([
      'bg-severity-medium',
      'bg-severity-critical',
      'bg-severity-high',
      'bg-severity-medium',
      'bg-severity-low',
      'bg-severity-info',
    ]);
    expect(list[0].getAttribute('aria-selected')).toBe('true');
  });

  it('picks an option with the mouse and closes', () => {
    trigger.click();
    fixture.detectChanges();
    options()[2].click();
    fixture.detectChanges();

    expect(emitted).toEqual(['High']);
    expect(options()).toEqual([]);
    expect(document.activeElement).toBe(trigger);
  });

  it('rolls back to the fallback', () => {
    fixture.componentRef.setInput('value', 'Low');
    fixture.detectChanges();
    trigger.click();
    fixture.detectChanges();
    expect(options()[4].getAttribute('aria-selected')).toBe('true');

    options()[0].click();

    expect(emitted).toEqual([null]);
  });

  it('works from the keyboard', () => {
    key('ArrowDown');
    expect(trigger.getAttribute('aria-activedescendant')).toBe(options()[0].id);

    key('ArrowDown');
    key('ArrowDown');
    expect(trigger.getAttribute('aria-activedescendant')).toBe(options()[2].id);
    key('Enter');
    expect(emitted).toEqual(['High']);
    expect(options()).toEqual([]);

    key('End');
    expect(trigger.getAttribute('aria-activedescendant')).toBe(options()[5].id);
    key('Escape');
    expect(options()).toEqual([]);
    expect(emitted).toEqual(['High']);
  });

  it('does not open while disabled', () => {
    fixture.componentRef.setInput('disabled', true);
    fixture.detectChanges();

    expect(trigger.disabled).toBe(true);
  });
});
