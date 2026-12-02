import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ProjectListPageComponent } from './project-list-page.component';

describe('ProjectListPageComponent', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [ProjectListPageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(response: object | null, status = 200) {
    const fixture = TestBed.createComponent(ProjectListPageComponent);
    fixture.detectChanges();
    TestBed.tick();
    http
      .expectOne('/api/projects')
      .flush(response, status === 200 ? undefined : { status, statusText: 'Error' });
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('lists projects returned by the API', async () => {
    const element = await render([
      {
        id: '1',
        name: 'alpha',
        repoUrl: 'https://github.com/acme/alpha',
        createdAt: '2026-01-01T00:00:00Z',
      },
    ]);

    expect(element.querySelectorAll('tbody tr').length).toBe(1);
    expect(element.textContent).toContain('alpha');
  });

  it('shows an empty state when there are no projects', async () => {
    const element = await render([]);

    expect(element.textContent).toContain('No projects yet');
  });

  it('shows an error when the API fails', async () => {
    const element = await render(null, 500);

    expect(element.querySelector('[role="alert"]')).toBeTruthy();
  });
});
