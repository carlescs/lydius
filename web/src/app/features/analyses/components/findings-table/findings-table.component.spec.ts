import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { FindingFilter, FindingGroupSummary, FindingItem } from '../../models/finding.model';
import { openDialog } from '../../../../testing/dialogs';
import { ListPlaceService, RETURN_TO_LIST } from '../../services/list-place.service';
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

  it('opens the first group with the worst issue, when that is critical or high', async () => {
    const groups = Array.from({ length: 6 }, (_, i) => group(`Group ${i}`));
    groups[1] = group('Group 1', { worst: 'High' });
    groups[3] = group('Group 3', { worst: 'Critical' });
    await render(groups);

    const open = headers().map((h) => h.getAttribute('aria-expanded') === 'true');
    expect(open).toEqual([false, false, false, true, false, false]);
    http.expectOne((r) => r.params.get('group') === 'Group 3').flush(page([finding(1)]));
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

  const box = (label: string) =>
    [...el().querySelectorAll<HTMLInputElement>('input[type="checkbox"]')].find((b) =>
      b.getAttribute('aria-label')?.startsWith(label),
    )!;

  it('opens the same groups when the user returns from a finding, and not otherwise', async () => {
    const groups = Array.from({ length: 7 }, (_, i) => group(`Group ${i}`));
    const open = () => headers().map((h) => h.getAttribute('aria-expanded') === 'true');
    const restoreScroll = vi
      .spyOn(TestBed.inject(ListPlaceService), 'restoreScroll')
      .mockReturnValue(() => undefined);
    await render(groups);
    headers()[4].click();
    fixture.detectChanges();
    TestBed.tick();
    http
      .expectOne((r) => r.params.get('group') === 'Group 4')
      .flush(page([finding(41), finding(42)]));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(el().querySelector('a[data-finding="42"]')).not.toBeNull();
    });
    el().querySelector<HTMLElement>('a[data-finding="42"]')!.click();
    await TestBed.inject(Router).navigateByUrl('/', { onSameUrlNavigation: 'reload' });

    await render(groups);
    expect(open()[4]).toBe(false);
    expect(restoreScroll).not.toHaveBeenCalled();

    await TestBed.inject(Router).navigateByUrl('/', {
      onSameUrlNavigation: 'reload',
      state: RETURN_TO_LIST,
    });
    await render(groups);
    expect(open()[4]).toBe(true);
    expect(restoreScroll.mock.calls[0][0].findingId).toBe(42);
  });

  it('has no checkboxes unless findings can be dismissed there', async () => {
    await render(null, [finding(1)]);
    expect(el().querySelector('input[type="checkbox"]')).toBeNull();
    expect(el().querySelectorAll('thead th')).toHaveLength(3);
  });

  it('dismisses the ticked findings together, leaving dismissed ones out', async () => {
    const dismissal = { reason: 'WontFix' as const, comment: null, by: 'ana', at: '2026-12-04' };
    await render(null, [finding(1), finding(2, { dismissal }), finding(3)]);
    fixture.componentRef.setInput('selectable', true);
    fixture.detectChanges();
    const emitted = vi.fn();
    fixture.componentInstance.dismissed.subscribe(emitted);

    expect(box('Select Message 2')).toBeUndefined();
    box('Select Message 1').click();
    fixture.detectChanges();
    expect(el().querySelector('[data-testid="selection-bar"]')?.textContent).toContain(
      '1 selected',
    );
    expect(box('Select every loaded finding').indeterminate).toBe(true);
    box('Select every loaded finding').click();
    fixture.detectChanges();
    const bar = el().querySelector('[data-testid="selection-bar"]')!;
    expect(bar.textContent).toContain('2 selected');

    bar.querySelector<HTMLButtonElement>('.btn-primary')!.click();
    const dialog = await openDialog();
    expect(dialog.textContent).toContain('Dismiss 2 findings?');
    dialog.querySelector('form')!.dispatchEvent(new Event('submit'));
    const request = http.expectOne('/api/analyses/a1/findings/dismissals');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({
      reason: 'FalsePositive',
      comment: null,
      findingIds: [1, 3],
    });
    request.flush({ ...dismissal, reason: 'FalsePositive' });
    await new Promise((r) => setTimeout(r));
    fixture.detectChanges();

    expect(emitted).toHaveBeenCalledOnce();
    expect(el().querySelector('[data-testid="selection-bar"]')).toBeNull();
  });

  it('forgets the ticks when the list changes, but not when more of it loads', async () => {
    await render(null, [finding(1)]);
    fixture.componentRef.setInput('selectable', true);
    fixture.detectChanges();
    box('Select Message 1').click();

    fixture.componentRef.setInput('filter', { ...filter, page: 2 });
    fixture.detectChanges();
    expect(el().querySelector('[data-testid="selection-bar"]')).not.toBeNull();
    fixture.componentRef.setInput('filter', { ...filter, severity: 'High' });
    fixture.detectChanges();
    fixture.detectChanges();
    expect(el().querySelector('[data-testid="selection-bar"]')).toBeNull();
  });
});

describe('FindingsTableComponent repeated issues', () => {
  let fixture: ComponentFixture<FindingsTableComponent>;
  const el = () => fixture.nativeElement as HTMLElement;
  const repeat = { key: 'k1', count: 3, newCount: 1 };
  const findings = [
    finding(1),
    finding(2, { ruleId: 'csharp/async', message: 'Blocks.', filePath: 'a.cs', repeat }),
    finding(3, {
      ruleId: 'csharp/async',
      message: 'Blocks.',
      filePath: 'b.cs',
      repeat,
      isNew: true,
    }),
    finding(4, { ruleId: 'csharp/async', message: 'Blocks.', filePath: 'c.cs', repeat }),
  ];

  beforeEach(async () => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    fixture = TestBed.createComponent(FindingsTableComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a1');
    fixture.componentRef.setInput('findings', findings);
    await settle();
  });

  // The virtual scroll viewport renders its rows after a measure.
  async function settle(): Promise<void> {
    fixture.detectChanges();
    TestBed.tick();
    await new Promise((r) => setTimeout(r, 30));
    fixture.detectChanges();
    TestBed.tick();
  }

  const toggle = () => el().querySelector<HTMLButtonElement>('button[aria-expanded]')!;
  const rows = () => [...el().querySelectorAll('tbody tr')];

  it('shows the message once with the number of locations, folded', () => {
    expect(rows()).toHaveLength(2);
    expect(toggle().getAttribute('aria-expanded')).toBe('false');
    expect(toggle().textContent).toContain('Blocks.');
    expect(toggle().textContent).toContain('1 new');
    expect(rows()[1].textContent).toContain('csharp/async');
    expect(rows()[1].textContent).toContain('3 locations');
    expect(el().querySelector('a[aria-label^="Blocks."]')).toBeNull();
  });

  it('opens to list each location as a link to its finding', async () => {
    toggle().click();
    await settle();

    expect(toggle().getAttribute('aria-expanded')).toBe('true');
    expect(rows()).toHaveLength(5);
    // Each location row links twice (under the message on phones, in the Location column otherwise).
    const links = [...el().querySelectorAll<HTMLAnchorElement>('a[aria-label^="Blocks."]')];
    expect(links.map((a) => a.getAttribute('aria-label'))).toEqual([
      'Blocks., a.cs:2',
      'Blocks., a.cs:2',
      'Blocks., b.cs:3',
      'Blocks., b.cs:3',
      'Blocks., c.cs:4',
      'Blocks., c.cs:4',
    ]);
    expect(links[2].getAttribute('href')).toBe('/projects/p1/analyses/a1/findings/3');
    expect(rows()[3].textContent).toContain('New');
  });
});
