import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { routes } from './app.routes';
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

  it('sends the old management pages to their place in the settings', async () => {
    await loadSession(http, currentUser());
    await router.navigateByUrl('/users');
    expect(router.url).toBe('/settings/users');
    await router.navigateByUrl('/projects/p1/settings');
    expect(router.url).toBe('/settings/projects/p1');
  });
});
