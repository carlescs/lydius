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
    return element;
  }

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

  it('sends the filters and sort as query params', async () => {
    const elementPromise = render({
      q: 'lodash',
      severity: 'High',
      ecosystem: 'npm',
      sort: 'published',
      page: 2,
    });
    const req = http.expectOne((r) => r.url === '/api/advisories');
    expect(req.request.params.get('q')).toBe('lodash');
    expect(req.request.params.get('severity')).toBe('High');
    expect(req.request.params.get('ecosystem')).toBe('npm');
    expect(req.request.params.get('sort')).toBe('published');
    expect(req.request.params.get('page')).toBe('2');
    req.flush(page);
    await elementPromise;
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

  it('defaults unknown sort to severity and truncates decimal page numbers', async () => {
    const elementPromise = render({ sort: undefined, page: '2.9' });
    const req = http.expectOne((r) => r.url === '/api/advisories');
    expect(req.request.params.get('sort')).toBe('severity');
    expect(req.request.params.get('page')).toBe('2');
    req.flush(page);
    await elementPromise;
  });

  it('resets page in the same navigation when a filter changes', async () => {
    const router = TestBed.inject(Router);
    const navigateSpy = vi.spyOn(router, 'navigate');
    const elementPromise = render({ page: 3 });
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
      queryParams: { severity: 'High', page: null },
      queryParamsHandling: 'merge',
    });
  });

  it('resets page when clearing all filters', async () => {
    const router = TestBed.inject(Router);
    const navigateSpy = vi.spyOn(router, 'navigate');
    const elementPromise = render({ q: 'lodash', severity: 'High', page: 2 });
    http.expectOne((req) => req.url === '/api/advisories').flush(page);
    const element = await elementPromise;
    fixture.detectChanges();

    const clearAll = Array.from(element.querySelectorAll('button')).find((b) =>
      b.textContent?.includes('Clear all'),
    )!;
    clearAll.click();

    expect(navigateSpy).toHaveBeenCalledWith([], {
      queryParams: { q: null, severity: null, ecosystem: null, page: null },
      queryParamsHandling: 'merge',
    });
  });

  it('distinguishes out-of-range page, empty filter results, and no synced advisories', async () => {
    const outOfRangePromise = render({ page: 5 });
    http
      .expectOne((req) => req.url === '/api/advisories')
      .flush({ items: [], total: 10, page: 5, pageSize: 50 });
    const outOfRange = await outOfRangePromise;
    fixture.detectChanges();
    expect(outOfRange.textContent).toContain('No advisories on this page.');

    const noMatchesPromise = render({ q: 'nonexistent' });
    http
      .expectOne((req) => req.url === '/api/advisories')
      .flush({ items: [], total: 0, page: 1, pageSize: 50 });
    const noMatches = await noMatchesPromise;
    fixture.detectChanges();
    expect(noMatches.textContent).toContain('No advisories match these filters.');

    const emptyPromise = render();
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
      queryParams: { sort: 'published', dir: 'desc', page: null },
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
      queryParams: { sort: 'published', dir: 'asc', page: null },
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
      queryParams: { sort: 'severity', dir: 'asc', page: null },
      queryParamsHandling: 'merge',
    });
  });
});
