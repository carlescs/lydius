import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { clickDialogButton, hasOpenDialog, openDialog } from '../../../../testing/dialogs';
import { analysisSummary, currentUser } from '../../../../testing/fixtures';
import { loadSession } from '../../../../testing/session';
import { ProjectSummary } from '../../models/project.model';
import { ProjectListPageComponent } from './project-list-page.component';

describe('ProjectListPageComponent', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [ProjectListPageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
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

  function project(overrides: Partial<ProjectSummary> = {}): ProjectSummary {
    return {
      id: 'p1',
      name: 'alpha',
      repoUrl: 'https://github.com/acme/alpha',
      mainBranch: 'main',
      createdAt: '2026-01-01T00:00:00Z',
      branchCount: 2,
      latestMainAnalysis: analysisSummary({ gate: 'Failed', newIssues: 2, existingIssues: 3 }),
      ...overrides,
    };
  }

  it('lists projects with the gate and open issues of main', async () => {
    const element = await render([
      project(),
      project({ id: 'p2', name: 'beta', latestMainAnalysis: null }),
    ]);

    const rows = element.querySelectorAll('tbody tr');
    expect(rows.length).toBe(2);
    expect(rows[0].querySelector('a')?.getAttribute('href')).toBe('/projects/p1');
    expect(rows[0].textContent).toContain('Failed');
    expect(rows[0].textContent).toContain('0123456');
    expect(rows[0].textContent).toContain('5');
    expect(rows[1].textContent).toContain('Not analyzed');
  });

  it('shows an empty state when there are no projects', async () => {
    const element = await render([]);

    expect(element.textContent).toContain('No projects yet');
  });

  it('shows an error when the API fails', async () => {
    const element = await render(null, 500);

    expect(element.querySelector('[role="alert"]')).toBeTruthy();
  });

  it('offers no project management to other users', async () => {
    await loadSession(http, currentUser({ isAdmin: false }));
    const element = await render([]);

    expect(element.textContent).not.toContain('Add project');
    expect(element.textContent).toContain('An admin adds them');
  });

  it('lets admins add a project and shows its token once', async () => {
    await loadSession(http, currentUser());
    const element = await render([]);
    [...element.querySelectorAll('button')]
      .find((b) => b.textContent?.includes('Add project'))!
      .click();
    const form = await openDialog();
    const field = (name: string) =>
      form.querySelector<HTMLInputElement>(`input[formControlName="${name}"]`)!;

    field('name').value = ' gamma ';
    field('name').dispatchEvent(new Event('input'));
    form.querySelector('form')!.dispatchEvent(new Event('submit'));

    const request = http.expectOne('/api/admin/projects');
    expect(request.request.body).toEqual({ name: 'gamma', repoUrl: null, mainBranch: 'main' });
    request.flush({ id: 'p3', name: 'gamma', mainBranch: 'main', token: 'the-new-token' });
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    http.expectOne('/api/projects').flush([project({ id: 'p3', name: 'gamma' })]);
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();

    const dialog = await openDialog();
    expect(dialog.querySelector<HTMLInputElement>('input[aria-label="CI token"]')?.value).toBe(
      'the-new-token',
    );
    expect(dialog.textContent).toContain('CI token for gamma');

    await clickDialogButton('Done');
    expect(await hasOpenDialog()).toBe(false);
  });
});
