import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DEFAULT_QUALITY_GATE_POLICY, QualityGatePolicy } from '../../models/quality-gate.model';
import { QualityGateEditorComponent } from './quality-gate-editor.component';

@Component({
  imports: [QualityGateEditorComponent],
  template: `<app-quality-gate-editor [policy]="policy()" (policyChange)="policy.set($event)" />`,
})
class HostComponent {
  readonly policy = signal<QualityGatePolicy>(DEFAULT_QUALITY_GATE_POLICY);
}

describe('QualityGateEditorComponent', () => {
  let fixture: ComponentFixture<HostComponent>;
  let element: HTMLElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({ imports: [HostComponent] });
    fixture = TestBed.createComponent(HostComponent);
    element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  });

  it('renders existing conditions and allows adding, editing, and removing them', async () => {
    expect(element.querySelectorAll('li[data-condition-index]')).toHaveLength(1);

    const addButton = [...element.querySelectorAll('button')].find((b) =>
      b.textContent?.includes('Add condition'),
    )!;
    addButton.click();
    await fixture.whenStable();

    expect(element.querySelectorAll('li[data-condition-index]')).toHaveLength(2);
    expect(fixture.componentInstance.policy().conditions[1]).toEqual({
      category: 'Code',
      scope: 'New',
      severity: 'Critical',
      match: 'AtOrAbove',
      maxIssues: 0,
    });

    const secondRow = element.querySelector('li[data-condition-index="1"]')!;
    const maxInput = secondRow.querySelector<HTMLInputElement>('input[type="number"]')!;
    maxInput.value = '3';
    maxInput.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    expect(fixture.componentInstance.policy().conditions[1].maxIssues).toBe(3);

    const removeButtons = element.querySelectorAll<HTMLButtonElement>(
      'button[aria-label="Remove condition"]',
    );
    removeButtons[0].click();
    await fixture.whenStable();

    expect(element.querySelectorAll('li[data-condition-index]')).toHaveLength(1);

    element.querySelector<HTMLButtonElement>('button[aria-label="Remove condition"]')!.click();
    await fixture.whenStable();

    expect(element.textContent).toContain('always pass the quality gate');
  });

  it('shows validation errors for invalid counts and duplicate conditions', async () => {
    const row = element.querySelector('li[data-condition-index="0"]')!;
    const maxInput = row.querySelector<HTMLInputElement>('input[type="number"]')!;
    maxInput.value = '-2';
    maxInput.dispatchEvent(new Event('input'));
    await fixture.whenStable();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'whole number between 0',
    );

    maxInput.value = '0';
    maxInput.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    expect(element.querySelector('[role="alert"]')).toBeNull();

    fixture.componentInstance.policy.set({
      conditions: [
        { scope: 'New', severity: 'High', match: 'AtOrAbove', maxIssues: 0 },
        { scope: 'New', severity: 'High', match: 'AtOrAbove', maxIssues: 2 },
      ],
    });
    await fixture.whenStable();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'distinct category, scope',
    );
  });

  it('adds, edits and removes coverage conditions without touching issue conditions', async () => {
    const add = [...element.querySelectorAll('button')].find((b) =>
      b.textContent?.includes('Add coverage condition'),
    )!;
    add.click();
    await fixture.whenStable();
    add.click();
    await fixture.whenStable();

    expect(fixture.componentInstance.policy()).toEqual({
      conditions: DEFAULT_QUALITY_GATE_POLICY.conditions,
      coverage: [
        { scope: 'New', metric: 'Lines', minPercent: 80 },
        { scope: 'New', metric: 'Branches', minPercent: 80 },
      ],
    });

    const row = element.querySelector('li[data-coverage-index="1"]')!;
    const scope = row.querySelector<HTMLSelectElement>('select[aria-label="Coverage scope"]')!;
    scope.value = 'Overall';
    scope.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    const min = row.querySelector<HTMLInputElement>('input[type="number"]')!;
    min.value = '65.5';
    min.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    expect(fixture.componentInstance.policy().coverage![1]).toEqual({
      scope: 'Overall',
      metric: 'Branches',
      minPercent: 65.5,
    });

    min.value = '120';
    min.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    expect(element.querySelector('[role="alert"]')?.textContent).toContain('between 0 and 100');

    const remove = () =>
      element.querySelector<HTMLButtonElement>('button[aria-label="Remove coverage condition"]');
    for (let button = remove(); button; button = remove()) {
      button.click();
      await fixture.whenStable();
    }
    expect(fixture.componentInstance.policy().coverage).toBeNull();
    expect(fixture.componentInstance.policy().conditions).toEqual(
      DEFAULT_QUALITY_GATE_POLICY.conditions,
    );
  });
});
