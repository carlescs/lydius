import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ExcludePathsDialogComponent } from './exclude-paths-dialog.component';

describe('ExcludePathsDialogComponent', () => {
  let http: HttpTestingController;
  const close = vi.fn();

  beforeEach(() => {
    close.mockReset();
    TestBed.configureTestingModule({
      imports: [ExcludePathsDialogComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: DialogRef, useValue: { close } },
        {
          provide: DIALOG_DATA,
          useValue: { projectId: 'p1', analysisId: 'a2', kinds: ['Sast', 'Secret'] },
        },
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render() {
    const fixture = TestBed.createComponent(ExcludePathsDialogComponent);
    fixture.detectChanges();
    http.expectOne('/api/projects/p1').flush({ id: 'p1', analysisExclusions: ['dist/'] });
    http
      .expectOne(
        (r) =>
          r.url === '/api/analyses/a2/findings?groupBy=file&dismissed=false&kind=Sast&kind=Secret',
      )
      .flush({
        items: [],
        total: 40,
        page: 1,
        pageSize: 50,
        facets: { severities: [], rules: [], newCount: 0, total: 40, dismissedCount: 0 },
        groupedBy: 'file',
        groups: [
          { key: 'vendor/lib/a.js', label: 'a.js', count: 30, worst: 'High', newCount: 0 },
          { key: 'vendor/lib/b.js', label: 'b.js', count: 6, worst: 'Low', newCount: 0 },
          { key: 'src/app.ts', label: 'app.ts', count: 4, worst: 'Low', newCount: 0 },
        ],
      });
    // Both answers arrive through promises.
    await new Promise((resolve) => setTimeout(resolve));
    fixture.detectChanges();
    return { fixture, element: fixture.nativeElement as HTMLElement };
  }

  it('offers the folders with most findings and adds the chosen ones to the exclusions', async () => {
    const { fixture, element } = await render();

    const labels = [...element.querySelectorAll('label')].map((l) =>
      l.textContent?.replace(/\s+/g, ' ').trim(),
    );
    expect(labels).toEqual(['vendor/36 issues', 'src/4 issues']);
    const save = [...element.querySelectorAll('button')].find((b) =>
      b.textContent?.includes('Exclude'),
    )!;
    expect(save.disabled).toBe(true);

    element.querySelector<HTMLInputElement>('input[type="checkbox"]')!.click();
    fixture.detectChanges();
    expect(save.textContent).toContain('Exclude 1 folder (36 issues)');
    save.click();

    const patch = http.expectOne('/api/admin/projects/p1');
    expect(patch.request.method).toBe('PATCH');
    expect(patch.request.body).toEqual({ analysisExclusions: ['dist/', 'vendor/'] });
    patch.flush({});
    await new Promise((resolve) => setTimeout(resolve));
    expect(close).toHaveBeenCalledWith(['vendor/']);
  });

  it('says when no folder holds several issues', async () => {
    const fixture = TestBed.createComponent(ExcludePathsDialogComponent);
    fixture.detectChanges();
    http.expectOne('/api/projects/p1').flush({ id: 'p1' });
    http
      .expectOne((r) => r.url.startsWith('/api/analyses/a2/findings'))
      .flush({ items: [], total: 0, page: 1, pageSize: 50, groupedBy: 'file', groups: [] });
    await new Promise((resolve) => setTimeout(resolve));
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('No folder holds more than one of these issues.');
    expect(element.querySelector('input[type="checkbox"]')).toBeNull();
  });

  it('says when the folders cannot be loaded', async () => {
    const fixture = TestBed.createComponent(ExcludePathsDialogComponent);
    fixture.detectChanges();
    http.expectOne('/api/projects/p1').flush({ id: 'p1' });
    http
      .expectOne((r) => r.url.startsWith('/api/analyses/a2/findings'))
      .flush(null, { status: 500, statusText: 'Server Error' });
    await new Promise((resolve) => setTimeout(resolve));
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'Could not load the folders of these issues.',
    );
    expect(element.textContent).not.toContain('No folder holds');
  });
});
