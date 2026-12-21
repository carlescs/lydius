import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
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
    TestBed.configureTestingModule({
      imports: [AdvisoriesPageComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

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
});
