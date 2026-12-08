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
    expect(element.querySelectorAll('li[data-condition-index]').length).toBe(1);

    const addButton = [...element.querySelectorAll('button')].find((b) =>
      b.textContent?.includes('Add condition'),
    )!;
    addButton.click();
    await fixture.whenStable();

    expect(element.querySelectorAll('li[data-condition-index]').length).toBe(2);
    expect(fixture.componentInstance.policy().conditions[1]).toEqual({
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

    expect(element.querySelectorAll('li[data-condition-index]').length).toBe(1);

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

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('distinct scope');
  });
});
