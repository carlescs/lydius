import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AdvisoryDetailPageComponent } from './advisory-detail-page.component';

describe('AdvisoryDetailPageComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<AdvisoryDetailPageComponent>;

  const detail = {
    id: 'GHSA-35jh-r3h4-6jhm',
    summary: 'Command Injection in lodash',
    severity: 'High',
    aliases: ['CVE-2021-23337'],
    published: '2021-05-06T16:05:51Z',
    modified: '2026-10-17T02:55:38Z',
    withdrawn: null,
    packages: [
      {
        ecosystem: 'npm',
        name: 'lodash',
        ranges: [
          {
            type: 'SEMVER',
            events: [
              { introduced: '0', fixed: null, lastAffected: null, limit: null },
              { introduced: null, fixed: '4.17.21', lastAffected: null, limit: null },
            ],
          },
        ],
        versions: [],
      },
    ],
    affected: [
      {
        projectId: 'p1',
        projectName: 'shop-api',
        analysisId: 'a1',
        findingId: 7,
        message: '',
        isNew: true,
        filePath: 'web/package-lock.json',
        packages: [{ name: 'lodash', version: '4.17.19' }],
      },
    ],
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [AdvisoryDetailPageComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(id = 'GHSA-35jh-r3h4-6jhm'): Promise<HTMLElement> {
    fixture = TestBed.createComponent(AdvisoryDetailPageComponent);
    fixture.componentRef.setInput('id', id);
    fixture.detectChanges();
    TestBed.tick();
    const element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
    return element;
  }

  it('shows the advisory detail with its affected ranges', async () => {
    const elementPromise = render();
    http.expectOne('/api/advisories/GHSA-35jh-r3h4-6jhm').flush(detail);
    const element = await elementPromise;
    fixture.detectChanges();

    expect(element.textContent).toContain('GHSA-35jh-r3h4-6jhm');
    expect(element.textContent).toContain('Command Injection in lodash');
    expect(element.textContent).toContain('CVE-2021-23337');
    expect(element.textContent).toContain('lodash');
    expect(element.textContent).toContain('introduced 0');
    expect(element.textContent).toContain('fixed 4.17.21');

    const osvLink = element.querySelector<HTMLAnchorElement>(
      'a[href="https://osv.dev/vulnerability/GHSA-35jh-r3h4-6jhm"]',
    );
    expect(osvLink).not.toBeNull();
    expect(osvLink?.getAttribute('target')).toBe('_blank');
    expect(osvLink?.getAttribute('rel')).toBe('noopener noreferrer');
  });

  it('leads to the projects it is open in, with the versions they use', async () => {
    const rendering = render();
    http.expectOne('/api/advisories/GHSA-35jh-r3h4-6jhm').flush(detail);
    const element = await rendering;

    expect(element.textContent).toContain('Your projects (1)');
    const link = element.querySelector('a[href="/projects/p1/analyses/a1/findings/7"]')!;
    expect(link.textContent).toBe('shop-api');
    expect(link.closest('li')?.textContent).toContain('lodash 4.17.19');
  });

  it('says when no project has it open', async () => {
    const rendering = render();
    http.expectOne('/api/advisories/GHSA-35jh-r3h4-6jhm').flush({ ...detail, affected: [] });
    expect((await rendering).textContent).toContain('Not open in any project');
  });

  it('says that a missing advisory does not exist', async () => {
    const elementPromise = render('GHSA-0000-0000-0000');
    http
      .expectOne('/api/advisories/GHSA-0000-0000-0000')
      .flush('', { status: 404, statusText: 'Not Found' });
    const element = await elementPromise;
    fixture.detectChanges();
    expect(element.querySelector('h1')?.textContent).toBe('Advisory not found');
    expect(element.querySelector('a')?.getAttribute('href')).toBe('/advisories');
  });

  it('renders multiple affected entries for the same package', async () => {
    const elementPromise = render();
    http.expectOne('/api/advisories/GHSA-35jh-r3h4-6jhm').flush({
      ...detail,
      packages: [
        detail.packages[0],
        {
          ecosystem: 'npm',
          name: 'lodash',
          ranges: [
            {
              type: 'SEMVER',
              events: [{ introduced: '4.0.0', fixed: null, lastAffected: null, limit: null }],
            },
          ],
          versions: [],
        },
      ],
    });
    const element = await elementPromise;
    fixture.detectChanges();

    expect(element.textContent).toContain('Affected packages (2)');
    expect(element.textContent).toContain('introduced 4.0.0');
  });
});
