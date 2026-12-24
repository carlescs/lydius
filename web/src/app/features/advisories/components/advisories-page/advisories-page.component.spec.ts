import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { vi } from 'vitest';
import { AdvisoriesPageComponent } from './advisories-page.component';

describe('AdvisoriesPageComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<AdvisoriesPageComponent>;

  const page = {
    items: [
      {
        id: 'GHSA-35jh-r3h4-6jhm',
        summary: 'Command Injection in lodash',
        severity: 'High',
        aliases: ['CVE-2021-23337'],
        published: '2021-05-06T16:05:51Z',
        modified: '2026-10-17T02:55:38Z',
        withdrawn: null,
        packages: [
          { ecosystem: 'npm', name: 'lodash' },
          { ecosystem: 'npm', name: 'lodash-es' },
        ],
        affected: [{ projectName: 'shop-api' }, { projectName: 'shop-api' }],
      },
    ],
    total: 1,
    page: 1,
    pageSize: 50,
  };

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      imports: [AdvisoriesPageComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    localStorage.clear();
    http.verify();
  });

  async function render(inputs: Record<string, unknown> = {}): Promise<HTMLElement> {
    fixture = TestBed.createComponent(AdvisoriesPageComponent);
    for (const [name, value] of Object.entries(inputs)) {
      fixture.componentRef.setInput(name, value);
    }
    fixture.detectChanges();
    TestBed.tick();
    const element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
    await settle();
    return element;
  }

  /** The virtual scroll viewport renders its rows after a measure. */
  async function settle(): Promise<void> {
    fixture.detectChanges();
    TestBed.tick();
    await new Promise((r) => setTimeout(r, 30));
    fixture.detectChanges();
    TestBed.tick();
  }

  /** Page `number` of a list of `total` advisories, 50 per page. */
  function pageOf(number: number, total: number, prefix = 'GHSA') {
    const start = (number - 1) * 50;
    const items = Array.from({ length: Math.min(50, total - start) }, (_, i) => ({
      ...page.items[0],
      id: `${prefix}-${start + i + 1}`,
    }));
    return { items, total, page: number, pageSize: 50 };
  }

  const list = (r: { url: string }) => r.url === '/api/advisories';
  const button = (element: HTMLElement, text: string) =>
    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(text));

  it('lists the advisories of the page', async () => {
    const elementPromise = render();
    http.expectOne((req) => req.url === '/api/advisories').flush(page);
    const element = await elementPromise;
    fixture.detectChanges();

    expect(element.textContent).toContain('GHSA-35jh-r3h4-6jhm');
    expect(element.textContent).toContain('Command Injection in lodash');
    expect(element.textContent).toContain('CVE-2021-23337');
    expect(element.textContent).toMatch(/\b\d{2}:\d{2}\b/);
    const link = element.querySelector<HTMLAnchorElement>(
      'a[href="/advisories/GHSA-35jh-r3h4-6jhm"]',
    );
    expect(link).toBeTruthy();
  });

  it('says when no advisory is open in the projects', async () => {
    const elementPromise = render({ scope: 'projects' });
    http.match(list).forEach((r) => r.flush({ items: [], total: 0, page: 1, pageSize: 50 }));
    const element = await elementPromise;

    expect(element.textContent).toContain('No advisories are open on your main branches.');
    expect(button(element, 'Show all advisories')).toBeTruthy();
  });

  it('sends the filters and sort as query params', async () => {
    const elementPromise = render({
      q: 'lodash',
      severity: 'High',
      ecosystem: 'npm',
      sort: 'published',
    });
    const req = http.expectOne((r) => r.url === '/api/advisories');
    expect(req.request.params.get('q')).toBe('lodash');
    expect(req.request.params.get('severity')).toBe('High');
    expect(req.request.params.get('ecosystem')).toBe('npm');
    expect(req.request.params.get('sort')).toBe('published');
    expect(req.request.params.get('page')).toBe('1');
    req.flush(page);
    await elementPromise;
  });

  it("lists the projects' advisories unless all are asked for, and names the projects", async () => {
    const rendering = render();
    const request = http.expectOne(list);
    expect(request.request.params.get('scope')).toBe('projects');
    request.flush(page);
    const element = await rendering;
    expect(element.querySelector('[title="shop-api"]')?.textContent?.trim()).toBe('shop-api');

    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    button(element, 'All advisories')!.click();
    expect(navigate).toHaveBeenCalledWith([], {
      queryParams: { scope: 'all' },
      queryParamsHandling: 'merge',
    });
    fixture.componentRef.setInput('scope', 'all');
    TestBed.tick();
    http.expectOne((r) => list(r) && r.params.get('scope') === 'all').flush(page);
  });

  it('offers every advisory when none affects a project', async () => {
    const rendering = render({ q: 'log4j' });
    http.expectOne(list).flush({ ...page, items: [], total: 0 });
    const element = await rendering;
    expect(element.textContent).toContain('No advisories affecting your projects match');
    expect(button(element, 'Search all advisories')).toBeDefined();
  });

  it('shows a load error when the request fails', async () => {
    const elementPromise = render();
    http
      .expectOne((req) => req.url === '/api/advisories')
      .flush('', { status: 500, statusText: 'Error' });
    const element = await elementPromise;
    fixture.detectChanges();
    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'Could not load the advisories.',
    );
  });

  it('defaults unknown sort to severity', async () => {
    const elementPromise = render({ sort: 'bogus' });
    const req = http.expectOne((r) => r.url === '/api/advisories');
    expect(req.request.params.get('sort')).toBe('severity');
    req.flush(page);
    await elementPromise;
  });

  it('puts a changed filter in the query string', async () => {
    const router = TestBed.inject(Router);
    const navigateSpy = vi.spyOn(router, 'navigate');
    const elementPromise = render();
    http.expectOne((req) => req.url === '/api/advisories').flush(page);
    const element = await elementPromise;
    fixture.detectChanges();

    const severitySelect = element.querySelector<HTMLSelectElement>(
      '[data-test="severity-filter"]',
    )!;
    severitySelect.value = 'High';
    severitySelect.dispatchEvent(new Event('change'));

    expect(navigateSpy).toHaveBeenCalledTimes(1);
    expect(navigateSpy).toHaveBeenCalledWith([], {
      queryParams: { severity: 'High' },
      queryParamsHandling: 'merge',
    });
  });

  it('clears all filters at once', async () => {
    const router = TestBed.inject(Router);
    const navigateSpy = vi.spyOn(router, 'navigate');
    const elementPromise = render({ q: 'lodash', severity: 'High' });
    http.expectOne((req) => req.url === '/api/advisories').flush(page);
    const element = await elementPromise;
    fixture.detectChanges();

    const clearAll = Array.from(element.querySelectorAll('button')).find((b) =>
      b.textContent?.includes('Clear all'),
    )!;
    clearAll.click();

    expect(navigateSpy).toHaveBeenCalledWith([], {
      queryParams: { q: null, severity: null, ecosystem: null },
      queryParamsHandling: 'merge',
    });
  });

  it('distinguishes empty filter results and no synced advisories', async () => {
    const noMatchesPromise = render({ scope: 'all', q: 'nonexistent' });
    http
      .expectOne((req) => req.url === '/api/advisories')
      .flush({ items: [], total: 0, page: 1, pageSize: 50 });
    const noMatches = await noMatchesPromise;
    fixture.detectChanges();
    expect(noMatches.textContent).toContain('No advisories match these filters.');

    const emptyPromise = render({ scope: 'all' });
    http
      .expectOne((req) => req.url === '/api/advisories')
      .flush({ items: [], total: 0, page: 1, pageSize: 50 });
    const empty = await emptyPromise;
    fixture.detectChanges();
    expect(empty.textContent).toContain('No advisories have been synced yet.');
  });

  it('deduplicates repeated package refs in the packages column', async () => {
    const elementPromise = render();
    http
      .expectOne((req) => req.url === '/api/advisories')
      .flush({
        ...page,
        items: [
          {
            ...page.items[0],
            packages: [
              { ecosystem: 'npm', name: 'lodash' },
              { ecosystem: 'npm', name: 'lodash' },
            ],
          },
        ],
      });
    const element = await elementPromise;
    fixture.detectChanges();

    expect(element.textContent?.match(/npm:lodash/g)?.length).toBe(1);
  });

  it('sorts from table headers, toggles direction, and persists to localStorage', async () => {
    const router = TestBed.inject(Router);
    const navigateSpy = vi.spyOn(router, 'navigate');
    const elementPromise = render();
    http.expectOne((req) => req.url === '/api/advisories').flush(page);
    const element = await elementPromise;
    fixture.detectChanges();

    element.querySelector<HTMLButtonElement>('[data-test="sort-published"]')!.click();

    expect(navigateSpy).toHaveBeenCalledWith([], {
      queryParams: { sort: 'published', dir: 'desc' },
      queryParamsHandling: 'merge',
    });
    expect(JSON.parse(localStorage.getItem('lydius.advisories.sort')!)).toEqual({
      sort: 'published',
      dir: 'desc',
    });

    TestBed.tick();
    const descReq = http.expectOne((r) => r.url === '/api/advisories');
    expect(descReq.request.params.get('sort')).toBe('published');
    expect(descReq.request.params.get('dir')).toBe('desc');
    descReq.flush(page);
    await fixture.whenStable();
    fixture.detectChanges();

    element.querySelector<HTMLButtonElement>('[data-test="sort-published"]')!.click();

    expect(navigateSpy).toHaveBeenCalledWith([], {
      queryParams: { sort: 'published', dir: 'asc' },
      queryParamsHandling: 'merge',
    });
    expect(JSON.parse(localStorage.getItem('lydius.advisories.sort')!)).toEqual({
      sort: 'published',
      dir: 'asc',
    });

    TestBed.tick();
    const ascReq = http.expectOne((r) => r.url === '/api/advisories');
    expect(ascReq.request.params.get('sort')).toBe('published');
    expect(ascReq.request.params.get('dir')).toBe('asc');
    ascReq.flush(page);
    await fixture.whenStable();
  });

  it('restores saved sort and direction from localStorage when query params are absent', async () => {
    localStorage.setItem('lydius.advisories.sort', JSON.stringify({ sort: 'id', dir: 'desc' }));
    const elementPromise = render();
    const req = http.expectOne((r) => r.url === '/api/advisories');
    expect(req.request.params.get('sort')).toBe('id');
    expect(req.request.params.get('dir')).toBe('desc');
    req.flush(page);
    const element = await elementPromise;
    fixture.detectChanges();

    expect(
      element.querySelector('[data-test="sort-id"]')?.closest('th')?.getAttribute('aria-sort'),
    ).toBe('descending');
  });

  it('toggles direction from the toolbar direction button', async () => {
    const router = TestBed.inject(Router);
    const navigateSpy = vi.spyOn(router, 'navigate');
    const elementPromise = render({ sort: 'severity', dir: 'desc' });
    http.expectOne((req) => req.url === '/api/advisories').flush(page);
    const element = await elementPromise;
    fixture.detectChanges();

    const dirButton = element.querySelector<HTMLButtonElement>('[data-test="sort-direction"]')!;
    dirButton.click();

    expect(navigateSpy).toHaveBeenCalledWith([], {
      queryParams: { sort: 'severity', dir: 'asc' },
      queryParamsHandling: 'merge',
    });
  });

  it('renders only the rows near the viewport', async () => {
    const elementPromise = render();
    http.expectOne(list).flush(pageOf(1, 50));
    const element = await elementPromise;

    const rows = element.querySelectorAll('tbody tr').length;
    expect(rows).toBeGreaterThan(0);
    expect(rows).toBeLessThan(50);
    expect(button(element, 'Load more')).toBeUndefined();
  });

  it('loads the next page after the current one and restarts when a filter changes', async () => {
    const elementPromise = render();
    http.expectOne(list).flush(pageOf(1, 120));
    const element = await elementPromise;

    button(element, 'Load more (50 of 120)')!.click();
    TestBed.tick();
    const second = http.expectOne(list);
    expect(second.request.params.get('page')).toBe('2');
    second.flush(pageOf(2, 120));
    await fixture.whenStable();
    await settle();
    expect(button(element, 'Load more (100 of 120)')).toBeDefined();

    fixture.componentRef.setInput('severity', 'Low');
    fixture.detectChanges();
    TestBed.tick();
    const filtered = http.expectOne(list);
    expect(filtered.request.params.get('page')).toBe('1');
    expect(filtered.request.params.get('severity')).toBe('Low');
    filtered.flush(pageOf(1, 60, 'LOW'));
    await fixture.whenStable();
    await settle();
    expect(element.textContent).toContain('LOW-1');
    expect(element.textContent).not.toContain('GHSA-');
    expect(button(element, 'Load more (50 of 60)')).toBeDefined();
  });

  it('keeps the loaded advisories when the next page fails, and retries that page', async () => {
    const elementPromise = render();
    http.expectOne(list).flush(pageOf(1, 120));
    const element = await elementPromise;

    button(element, 'Load more')!.click();
    TestBed.tick();
    http.expectOne(list).flush('', { status: 500, statusText: 'Error' });
    await fixture.whenStable();
    await settle();
    expect(element.textContent).toContain('GHSA-1');
    expect(element.textContent).toContain('Could not load more items.');

    button(element, 'Retry')!.click();
    TestBed.tick();
    const retried = http.expectOne(list);
    expect(retried.request.params.get('page')).toBe('2');
    retried.flush(pageOf(2, 120));
    await fixture.whenStable();
  });
});
