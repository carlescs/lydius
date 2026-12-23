import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { BranchRetentionRule } from '../../models/branch-retention.model';
import { BranchRetentionEditorComponent } from './branch-retention-editor.component';

@Component({
  imports: [BranchRetentionEditorComponent],
  template: `<app-branch-retention-editor
    [rules]="rules()"
    mainBranch="master"
    (rulesChange)="rules.set($event)"
  />`,
})
class HostComponent {
  readonly rules = signal<readonly BranchRetentionRule[]>([
    { pattern: 'claude/*', days: 7 },
    { pattern: 'feature/*', days: 14 },
  ]);
}

describe('BranchRetentionEditorComponent', () => {
  let fixture: ComponentFixture<HostComponent>;
  let element: HTMLElement;

  const button = (label: string, index = 0) =>
    element.querySelectorAll<HTMLButtonElement>(`button[aria-label="${label}"]`)[index];
  const type = async (input: HTMLInputElement, value: string) => {
    input.value = value;
    input.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  };

  beforeEach(async () => {
    TestBed.configureTestingModule({ imports: [HostComponent] });
    fixture = TestBed.createComponent(HostComponent);
    element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  });

  it('adds, edits, reorders and removes rules', async () => {
    expect(element.querySelectorAll('li[data-rule-index]')).toHaveLength(2);

    [...element.querySelectorAll('button')]
      .find((b) => b.textContent?.includes('Add rule'))!
      .click();
    await fixture.whenStable();
    const patterns = element.querySelectorAll<HTMLInputElement>(
      'input[aria-label="Branch pattern"]',
    );
    const days = element.querySelectorAll<HTMLInputElement>(
      'input[aria-label="Days without an analysis"]',
    );
    await type(patterns[2], 'qa');
    await type(days[2], '90');
    expect(fixture.componentInstance.rules()[2]).toEqual({ pattern: 'qa', days: 90 });

    button('Move rule down', 0).click();
    await fixture.whenStable();
    expect(fixture.componentInstance.rules().map((r) => r.pattern)).toEqual([
      'feature/*',
      'claude/*',
      'qa',
    ]);
    expect(button('Move rule up', 0).disabled).toBe(true);
    expect(button('Move rule down', 2).disabled).toBe(true);

    button('Remove rule', 1).click();
    await fixture.whenStable();
    expect(fixture.componentInstance.rules().map((r) => r.pattern)).toEqual(['feature/*', 'qa']);
  });

  it('reports invalid rules', async () => {
    fixture.componentInstance.rules.set([
      { pattern: 'qa', days: 90 },
      { pattern: 'qa', days: 7 },
    ]);
    await fixture.whenStable();
    expect(element.querySelector('[role="alert"]')?.textContent).toContain('already used');
  });

  it('tells which rule applies to a branch name', async () => {
    const tryInput = element.querySelector<HTMLInputElement>(
      'input[placeholder="claude/fix-login"]',
    )!;

    await type(tryInput, 'claude/fix-login');
    expect(element.textContent).toContain('Rule 1 (claude/*) removes it after 7 days');

    await type(tryInput, 'develop');
    expect(element.textContent).toContain('No rule matches');

    await type(tryInput, 'master');
    expect(element.textContent).toContain('The main branch is never removed.');
  });
});
