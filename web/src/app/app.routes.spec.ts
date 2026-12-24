import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { routes } from './app.routes';
import { SidebarService } from './services/sidebar.service';
import { currentUser } from './testing/fixtures';
import { loadSession } from './testing/session';

describe('app routes', () => {
  let http: HttpTestingController;
  let router: Router;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
  });

  it('sends signed-out visitors from the overview to sign in', async () => {
    await loadSession(http, null);
    await router.navigateByUrl('/');
    expect(router.url).toBe('/sign-in');
  });

  it('sends signed-out visitors from other pages to sign in, coming back afterwards', async () => {
    await loadSession(http, null);
    await router.navigateByUrl('/projects');
    expect(router.url).toBe('/sign-in?returnUrl=%2Fprojects');
  });

  it('opens the overview for signed-in users', async () => {
    await loadSession(http, currentUser());
    await router.navigateByUrl('/');
    expect(router.url).toBe('/');
  });

  it('sends signed-in users away from sign in', async () => {
    await loadSession(http, currentUser());
    await router.navigateByUrl('/sign-in');
    expect(router.url).toBe('/');
  });

  it('opens the settings on their projects section for admins', async () => {
    await loadSession(http, currentUser());
    await router.navigateByUrl('/settings');
    expect(router.url).toBe('/settings/projects');
  });

  it('keeps other users out of the settings', async () => {
    await loadSession(http, currentUser({ isAdmin: false }));
    await router.navigateByUrl('/settings/users');
    expect(router.url).toBe('/');
  });

  it('opens the tasks in the settings for admins', async () => {
    await loadSession(http, currentUser());
    await router.navigateByUrl('/settings/tasks');
    expect(router.url).toBe('/settings/tasks');
  });

  it('keeps other users out of the tasks', async () => {
    await loadSession(http, currentUser({ isAdmin: false }));
    await router.navigateByUrl('/tasks');
    expect(router.url).toBe('/');
  });

  it('sends the old management pages to their place in the settings', async () => {
    await loadSession(http, currentUser());
    await router.navigateByUrl('/users');
    expect(router.url).toBe('/settings/users');
    await router.navigateByUrl('/tasks');
    expect(router.url).toBe('/settings/tasks');
    await router.navigateByUrl('/projects/p1/settings');
    expect(router.url).toBe('/settings/projects/p1');
  });

  it('keeps the project menu on an analysis, a finding and a fixed finding', async () => {
    await loadSession(http, currentUser());
    const sidebar = TestBed.inject(SidebarService);
    for (const url of [
      '/projects/p1/analyses/a1',
      '/projects/p1/analyses/a1/findings/7',
      '/projects/p1/analyses/a1/fixed/7',
    ]) {
      await router.navigateByUrl(url);
      expect(router.url).toBe(url);
      expect(sidebar.menu()?.scope).toBe('/projects/p1');
      const current = sidebar.menu()!.items.filter((item) => sidebar.isActiveUnder(item));
      expect(current.map((item) => item.label)).toEqual(['Analyses']);
    }
  });

  it("has a project's analyses at their own page, in its menu", async () => {
    await loadSession(http, currentUser());
    await router.navigateByUrl('/projects/p1/analyses');
    expect(router.url).toBe('/projects/p1/analyses');
    expect(TestBed.inject(SidebarService).menu()?.scope).toBe('/projects/p1');
  });

  it('moves old analysis links under their project, keeping the query', async () => {
    await loadSession(http, currentUser());
    const navigation = router.navigateByUrl('/analyses/a1/findings/7?severity=High');
    await vi
      .waitFor(() => http.expectOne('/api/analyses/a1'), { timeout: 5000 })
      .then((req) => req.flush({ projectId: 'p1', projectName: 'P', analysis: {} }));
    await navigation;
    expect(router.url).toBe('/projects/p1/analyses/a1/findings/7?severity=High');
  });

  it('shows not found for an old link to an unknown analysis', async () => {
    await loadSession(http, currentUser());
    const navigation = router.navigateByUrl('/analyses/nope');
    await vi
      .waitFor(() => http.expectOne('/api/analyses/nope'), { timeout: 5000 })
      .then((req) => req.flush({}, { status: 404, statusText: 'Not Found' }));
    await navigation;
    expect(router.url).toBe('/analyses/nope');
  });
});
