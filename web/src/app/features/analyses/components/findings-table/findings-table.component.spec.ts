import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { FindingFilter, FindingGroupSummary, FindingItem } from '../../models/finding.model';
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

const group = (key: string, over: Partial<FindingGroupSummary> = {}): FindingGroupSummary => ({
  key,
  label: key,
  count: 2,
  worst: 'Low',
  newCount: 0,
  ...over,
});

const filter: FindingFilter = { newOnly: false, page: 1, groupBy: 'ruleGroup' };

describe('FindingsTableComponent grouping', () => {
  let fixture: ComponentFixture<FindingsTableComponent>;
  let http: HttpTestingController;
  const el = () => fixture.nativeElement as HTMLElement;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  // Open groups ask for their findings; the tests that do not look at them leave those requests open.
  afterEach(() => http.match(() => true));

  async function render(
    groups: FindingGroupSummary[] | null,
    findings: FindingItem[] = [],
  ): Promise<void> {
    fixture = TestBed.createComponent(FindingsTableComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a1');
    fixture.componentRef.setInput('findings', findings);
    fixture.componentRef.setInput('groups', groups);
    fixture.componentRef.setInput('groupBy', groups ? 'ruleGroup' : 'none');
    fixture.componentRef.setInput('filter', filter);
    fixture.detectChanges();
    TestBed.tick();
    await new Promise((r) => setTimeout(r, 30));
    fixture.detectChanges();
    TestBed.tick();
  }

  const headers = () => [...el().querySelectorAll<HTMLButtonElement>('button[aria-expanded]')];

  const page = (items: FindingItem[], total = items.length) => ({
    items,
    total,
    page: 1,
    pageSize: 50,
    facets: { severities: [], rules: [], newCount: 0, total, dismissedCount: 0 },
  });

  it('lists findings flat without group headers', async () => {
    await render(null, [finding(1), finding(2)]);

    expect(headers()).toHaveLength(0);
    expect(el().querySelectorAll('tbody tr')).toHaveLength(2);
  });

  it('shows a header per group with count, worst severity and new findings', async () => {
    await render([
      group('Injection', { count: 13, worst: 'Critical', newCount: 1 }),
      group('Crypto'),
    ]);

    const [first, second] = headers();
    expect(first.textContent).toContain('Injection');
    expect(first.textContent).toContain('13');
    expect(first.textContent).toContain('Critical');
    expect(first.textContent).toContain('1 new');
    expect(second.textContent).toContain('Crypto');
  });

  it('loads the findings of a group when it is opened, with the filter and the group key', async () => {
    await render([group('Injection')]);
    // Few groups start open: the first request asks for this group's findings.
    const request = http.expectOne(
      (r) => r.url === '/api/analyses/a1/findings' && r.params.get('group') === 'Injection',
    );
    expect(request.request.params.get('groupBy')).toBe('ruleGroup');
    expect(request.request.params.get('pageSize')).toBe('50');
    request.flush(page([finding(1), finding(2)]));
    await fixture.whenStable();
    fixture.detectChanges();

    expect(el().querySelectorAll('tbody tr')).toHaveLength(3);
  });

  it('folds a group and does not load it while it is closed', async () => {
    await render([group('Injection')]);
    http.expectOne((r) => r.params.get('group') === 'Injection').flush(page([finding(1)]));
    headers()[0].click();
    fixture.detectChanges();

    expect(headers()[0].getAttribute('aria-expanded')).toBe('false');
  });

  it('starts collapsed from six groups on, and expands all on request', async () => {
    await render(Array.from({ length: 6 }, (_, i) => group(`Group ${i}`)));
    expect(headers().every((h) => h.getAttribute('aria-expanded') === 'false')).toBe(true);
    http.expectNone((r) => r.params.has('group'));

    const expandAll = [...el().querySelectorAll<HTMLButtonElement>('button')].find((b) =>
      b.textContent?.includes('Expand all'),
    )!;
    expandAll.click();
    fixture.detectChanges();
    TestBed.tick();

    expect(headers().every((h) => h.getAttribute('aria-expanded') === 'true')).toBe(true);
    http.match((r) => r.params.has('group')).forEach((r) => r.flush(page([])));
  });

  it('shows more of a big group, 50 at a time', async () => {
    await render([group('Injection', { count: 120 })]);
    http
      .expectOne((r) => r.params.get('group') === 'Injection')
      .flush(
        page(
          Array.from({ length: 50 }, (_, i) => finding(i + 1)),
          120,
        ),
      );
    await fixture.whenStable();
    fixture.detectChanges();

    const more = [...el().querySelectorAll('button')].find((b) =>
      b.textContent?.includes('Show more'),
    )!;
    expect(more.textContent).toContain('50 of 120');
    more.click();
    fixture.detectChanges();
    TestBed.tick();

    const next = http.expectOne((r) => r.params.get('group') === 'Injection');
    expect(next.request.params.get('pageSize')).toBe('100');
    next.flush(
      page(
        Array.from({ length: 100 }, (_, i) => finding(i + 1)),
        120,
      ),
    );
  });
});
