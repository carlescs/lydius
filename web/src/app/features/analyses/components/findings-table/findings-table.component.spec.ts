import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { FindingGroupBy, FindingItem } from '../../models/finding.model';
import { FindingsTableComponent } from './findings-table.component';

const finding = (id: number, over: Partial<FindingItem> = {}): FindingItem => ({
  id,
  fingerprint: `f${id}`,
  ruleId: `rule-${id}`,
  kind: 'Sast',
  severity: 'Low',
  filePath: 'a.cs',
  line: id,
  message: `Message ${id}`,
  helpUri: null,
  isNew: false,
  ruleGroup: 'Injection',
  ...over,
});

describe('FindingsTableComponent grouping', () => {
  let fixture: ComponentFixture<FindingsTableComponent>;
  const el = () => fixture.nativeElement as HTMLElement;

  function render(findings: FindingItem[], groupBy: FindingGroupBy): void {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    fixture = TestBed.createComponent(FindingsTableComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a1');
    fixture.componentRef.setInput('findings', findings);
    fixture.componentRef.setInput('groupBy', groupBy);
    fixture.detectChanges();
  }

  const headers = () => [
    ...el().querySelectorAll<HTMLButtonElement>('tbody button[aria-expanded]'),
  ];

  it('lists findings flat without group headers', () => {
    render([finding(1), finding(2)], 'none');

    expect(headers()).toHaveLength(0);
    expect(el().querySelectorAll('tbody tr')).toHaveLength(2);
  });

  it('shows a header per group with count, worst severity and new findings', () => {
    render(
      [
        finding(1, { severity: 'Critical', isNew: true }),
        finding(2),
        finding(3, { ruleGroup: 'Cryptography' }),
      ],
      'ruleGroup',
    );

    const [first, second] = headers();
    expect(first.textContent).toContain('Injection');
    expect(first.textContent).toContain('2');
    expect(first.textContent).toContain('Critical');
    expect(first.textContent).toContain('1 new');
    expect(second.textContent).toContain('Cryptography');
    expect(el().querySelectorAll('tbody tr')).toHaveLength(5);
  });

  it('folds a group and collapses everything from six groups on', () => {
    render([finding(1)], 'ruleGroup');
    headers()[0].click();
    fixture.detectChanges();
    expect(headers()[0].getAttribute('aria-expanded')).toBe('false');
    expect(el().querySelectorAll('tbody tr')).toHaveLength(1);
  });

  it('starts collapsed when there are many groups, and expands all on request', () => {
    render(
      Array.from({ length: 7 }, (_, i) => finding(i + 1, { ruleGroup: `Group ${i}` })),
      'ruleGroup',
    );
    expect(headers().every((h) => h.getAttribute('aria-expanded') === 'false')).toBe(true);

    const expandAll = [...el().querySelectorAll<HTMLButtonElement>('button')].find((b) =>
      b.textContent?.includes('Expand all'),
    )!;
    expandAll.click();
    fixture.detectChanges();

    expect(headers().every((h) => h.getAttribute('aria-expanded') === 'true')).toBe(true);
  });
});
