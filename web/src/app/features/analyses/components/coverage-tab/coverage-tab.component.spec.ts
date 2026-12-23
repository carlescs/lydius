import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { coverageTotals } from '../../../../testing/fixtures';
import { CoverageFileItem, CoverageFilesPage, CoverageFilter } from '../../models/coverage.model';
import { CoverageTabComponent } from './coverage-tab.component';

describe('CoverageTabComponent', () => {
  let http: HttpTestingController;

  function file(overrides: Partial<CoverageFileItem>): CoverageFileItem {
    return {
      path: 'src/Calc.cs',
      coverableLines: 10,
      coveredLines: 6,
      branches: 4,
      coveredBranches: 3,
      newCoverableLines: 5,
      newCoveredLines: 2,
      linePercent: 60,
      newLinePercent: 40,
      ...overrides,
    };
  }

  const page: CoverageFilesPage = {
    coverage: coverageTotals({ branches: 4, coveredBranches: 3, branchPercent: 75 }),
    newCodeKnown: true,
    items: [
      file({}),
      file({ path: 'web/math.ts', newCoverableLines: 0, newCoveredLines: 0, newLinePercent: null }),
    ],
    total: 2,
    page: 1,
    pageSize: 50,
  };

  const filter: CoverageFilter = { newOnly: false, sort: 'Uncovered', page: 1 };

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [CoverageTabComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(
    result: CoverageFilesPage = page,
    current: CoverageFilter = filter,
  ): Promise<ComponentFixture<CoverageTabComponent>> {
    const fixture = TestBed.createComponent(CoverageTabComponent);
    fixture.componentRef.setInput('analysisId', 'a2');
    fixture.componentRef.setInput('filter', current);
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne((r) => r.url === '/api/analyses/a2/coverage').flush(result);
    await fixture.whenStable();
    return fixture;
  }

  it('shows the totals and the files', async () => {
    const element = (await render()).nativeElement as HTMLElement;

    const stats = element.querySelector('dl[aria-label="Coverage"]')!.textContent!;
    expect(stats).toContain('80%');
    expect(stats).toContain('80 of 100 covered');
    expect(stats).toContain('75%');
    expect(stats).toContain('6 of 10 changed lines covered');
    const rows = element.querySelectorAll('tbody tr');
    expect(rows).toHaveLength(2);
    expect(rows[0].textContent).toContain('src/Calc.cs');
    expect(rows[0].textContent).toContain('60%');
    expect(rows[0].textContent).toContain('3 / 4');
    expect(rows[0].textContent).toContain('40%');
    expect(rows[1].textContent).toContain('–');
  });

  it('sends the filter from its input', async () => {
    const fixture = TestBed.createComponent(CoverageTabComponent);
    fixture.componentRef.setInput('analysisId', 'a2');
    fixture.componentRef.setInput('filter', {
      file: 'calc',
      newOnly: true,
      sort: 'Coverage',
      page: 2,
    } satisfies CoverageFilter);
    fixture.detectChanges();
    TestBed.tick();

    const request = http.expectOne((r) => r.url === '/api/analyses/a2/coverage');
    expect(request.request.params.get('path')).toBe('calc');
    expect(request.request.params.get('newOnly')).toBe('true');
    expect(request.request.params.get('sort')).toBe('Coverage');
    expect(request.request.params.get('page')).toBe('1');
    expect(request.request.params.get('pageSize')).toBe('50');
    request.flush(page);
  });

  it('loads more coverage files when requested', async () => {
    const fixture = TestBed.createComponent(CoverageTabComponent);
    fixture.componentRef.setInput('analysisId', 'a2');
    fixture.componentRef.setInput('filter', filter);
    fixture.detectChanges();
    TestBed.tick();
    http
      .expectOne((r) => r.url === '/api/analyses/a2/coverage')
      .flush({
        ...page,
        items: [file({ path: 'a.cs' })],
        total: 2,
        page: 1,
        pageSize: 1,
      });
    await new Promise((r) => setTimeout(r, 30));
    fixture.detectChanges();
    TestBed.tick();
    const element = fixture.nativeElement as HTMLElement;

    const next = http.expectOne((r) => r.url === '/api/analyses/a2/coverage');
    expect(next.request.params.get('page')).toBe('2');
    next.flush({
      ...page,
      items: [file({ path: 'b.cs' })],
      total: 2,
      page: 2,
      pageSize: 1,
    });
    await new Promise((r) => setTimeout(r, 30));
    fixture.detectChanges();

    const rows = element.querySelectorAll('tbody tr');
    expect(rows).toHaveLength(2);
    expect(rows[0].textContent).toContain('a.cs');
    expect(rows[1].textContent).toContain('b.cs');
  });

  it('emits filter changes', async () => {
    const fixture = await render();
    const changes: unknown[] = [];
    fixture.componentInstance.filterChange.subscribe((c) => changes.push(c));
    const element = fixture.nativeElement as HTMLElement;

    const search = element.querySelector<HTMLInputElement>('input[type="search"]')!;
    search.value = ' math ';
    search.dispatchEvent(new Event('change'));
    element.querySelector<HTMLInputElement>('input[type="checkbox"]')!.click();
    const sort = element.querySelector<HTMLSelectElement>('select')!;
    sort.value = 'Path';
    sort.dispatchEvent(new Event('change'));

    expect(changes).toEqual([{ file: 'math' }, { newOnly: true }, { sort: 'Path' }]);
  });

  it('lists the lines no test ran when a file opens', async () => {
    const fixture = await render();
    const element = fixture.nativeElement as HTMLElement;

    const toggle = element.querySelector<HTMLButtonElement>('tbody button')!;
    toggle.click();
    fixture.detectChanges();
    TestBed.tick();
    const request = http.expectOne((r) => r.url === '/api/analyses/a2/coverage/file');
    expect(request.request.params.get('path')).toBe('src/Calc.cs');
    request.flush({
      file: page.items[0],
      lines: [
        [3, 0],
        [4, 0],
        [5, 2],
        [9, 0],
        [12, 1, 2, 1],
      ],
      changedLines: [4, 5, 9],
      uncovered: '3–4, 9',
    });
    await fixture.whenStable();

    expect(toggle.getAttribute('aria-expanded')).toBe('true');
    const detail = element.querySelectorAll('tbody tr')[1].textContent!.replace(/\s+/g, ' ');
    expect(detail).toContain('Lines no test ran:3–4, 9');
    expect(detail).toContain('Changed lines no test ran:4, 9');

    toggle.click();
    await fixture.whenStable();
    expect(element.querySelectorAll('tbody tr')).toHaveLength(2);
  });

  it('hides new-code columns when the scan could not tell what changed', async () => {
    const element = (
      await render({
        ...page,
        coverage: coverageTotals({
          newCoverableLines: null,
          newCoveredLines: null,
          newLinePercent: null,
        }),
        newCodeKnown: false,
      })
    ).nativeElement as HTMLElement;

    expect(element.querySelector('input[type="checkbox"]')).toBeNull();
    expect(element.querySelectorAll('thead th')).toHaveLength(4);
    expect(element.textContent).toContain('Not measured');
  });

  it('explains how to add coverage when the analysis has none', async () => {
    const element = (
      await render({ ...page, coverage: null, newCodeKnown: false, items: [], total: 0 })
    ).nativeElement as HTMLElement;

    expect(element.textContent).toContain('This analysis has no coverage.');
    expect(element.querySelector('table')).toBeNull();
  });
});
