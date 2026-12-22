import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FindingFacets, FindingFilter } from '../../models/finding.model';
import { FindingsFiltersComponent } from './findings-filters.component';

describe('FindingsFiltersComponent', () => {
  let fixture: ComponentFixture<FindingsFiltersComponent>;
  let changes: Partial<FindingFilter>[];
  const el = () => fixture.nativeElement as HTMLElement;

  const facets: FindingFacets = {
    severities: [
      { severity: 'High', count: 3 },
      { severity: 'Low', count: 1 },
    ],
    rules: [
      { ruleId: 'a/sql', count: 2, group: 'Injection' },
      { ruleId: 'a/xss', count: 1, group: 'Injection' },
      { ruleId: 'a/tls', count: 1, group: 'Cryptography' },
    ],
    newCount: 0,
    total: 4,
    dismissedCount: 2,
  };

  function render(
    filter: Partial<FindingFilter> = {},
    groupBy: 'none' | 'ruleGroup' | null = 'none',
  ) {
    fixture = TestBed.createComponent(FindingsFiltersComponent);
    changes = [];
    fixture.componentInstance.filterChange.subscribe((c) => changes.push(c));
    fixture.componentRef.setInput('facets', facets);
    fixture.componentRef.setInput('filter', { newOnly: false, page: 1, ...filter });
    fixture.componentRef.setInput('total', 4);
    fixture.componentRef.setInput('groupBy', groupBy);
    fixture.detectChanges();
  }

  const select = (label: string) =>
    [...el().querySelectorAll<HTMLSelectElement>('select')].find(
      (s) =>
        s.closest('label')?.textContent?.includes(label) || s.getAttribute('aria-label') === label,
    )!;

  function choose(label: string, value: string): void {
    const s = select(label);
    s.value = value;
    s.dispatchEvent(new Event('change'));
  }

  it('lists rules in sections by rule group and leaves out severities without findings', () => {
    render();

    expect([...el().querySelectorAll('optgroup')].map((g) => g.label)).toEqual([
      'Cryptography',
      'Injection',
    ]);
    expect([...select('Severity').options].map((o) => o.value)).toEqual(['', 'High', 'Low']);
  });

  it('disables "New only" when nothing is new', () => {
    render();

    expect(el().querySelector<HTMLInputElement>('input[type=checkbox]')!.disabled).toBe(true);
  });

  it('emits each control change', () => {
    render();

    choose('Severity', 'High');
    choose('Rule', 'a/sql');
    choose('Dismissed', 'only');
    choose('Sort by', 'location');
    choose('Group by', 'file');

    expect(changes).toEqual([
      { severity: 'High' },
      { ruleId: 'a/sql' },
      { dismissed: 'only' },
      { sort: 'location' },
      { groupBy: 'file' },
    ]);
  });

  it('shows a chip per filter that removes it, and clears them all', () => {
    render({ q: 'sql', severity: 'High', ruleId: 'a/sql', newOnly: true, dismissed: 'show' });
    const remove = (label: string) =>
      el()
        .querySelector<HTMLButtonElement>(`button[aria-label="Remove filter: ${label}"]`)!
        .click();

    expect(el().textContent).toContain('4 findings');
    remove('“sql”');
    remove('High');
    remove('a/sql');
    remove('New only');
    remove('Including dismissed');
    [...el().querySelectorAll('button')].find((b) => b.textContent?.includes('Clear all'))!.click();

    expect(changes).toEqual([
      { q: undefined },
      { severity: undefined },
      { ruleId: undefined },
      { newOnly: false },
      { dismissed: undefined },
      {
        q: undefined,
        severity: undefined,
        ruleId: undefined,
        newOnly: false,
        existingOnly: false,
        dismissed: undefined,
        blocking: false,
      },
    ]);
  });

  it('shows the blocking issues as a chip that turns them off', () => {
    const emitted: Partial<FindingFilter>[] = [];
    const fixture = TestBed.createComponent(FindingsFiltersComponent);
    fixture.componentRef.setInput('facets', facets);
    fixture.componentRef.setInput('filter', { newOnly: false, page: 1, blocking: true });
    fixture.componentInstance.filterChange.subscribe((c) => emitted.push(c));
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.textContent).toContain('Failing the gate');
    element
      .querySelector<HTMLButtonElement>('[aria-label="Remove filter: Failing the gate"]')!
      .click();
    expect(emitted).toEqual([{ blocking: false }]);
  });

  it('counts the findings that match among the open ones', () => {
    render({ severity: 'Low' });

    expect(el().textContent).toContain('4 of 4 findings');
  });

  it('has no group control without a grouping', () => {
    render({}, null);

    expect(el().querySelector('select[aria-label="Group by"]')).toBeNull();
  });
});
