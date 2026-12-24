import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { Session } from '../models/session.model';
import { AuthService } from '../services/auth.service';
import { ToastService } from '../services/toast.service';
import { currentUser } from '../testing/fixtures';
import {
  adminGuard,
  setupCompleteGuard,
  setupRequiredGuard,
  signedInGuard,
  signedOutGuard,
} from './auth.guard';

@Component({ template: '' })
class BlankComponent {}

describe('auth guards', () => {
  let http: HttpTestingController;
  let router: Router;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([
          { path: 'setup', component: BlankComponent, canActivate: [setupRequiredGuard] },
          {
            path: '',
            canActivateChild: [setupCompleteGuard],
            children: [
              { path: 'sign-in', component: BlankComponent, canActivate: [signedOutGuard] },
              {
                path: '',
                canActivateChild: [signedInGuard],
                children: [
                  { path: '', component: BlankComponent },
                  { path: 'projects', component: BlankComponent },
                  { path: 'users', component: BlankComponent, canActivate: [adminGuard] },
                ],
              },
            ],
          },
        ]),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
  });

  afterEach(() => http.verify());

  async function navigate(url: string, session: Session): Promise<string> {
    const loaded = TestBed.inject(AuthService).session();
    http.expectOne('/api/auth/session').flush(session);
    await loaded;
    await router.navigateByUrl(url);
    return router.url;
  }

  it('sends every page to the setup assistant while setup is required', async () => {
    expect(await navigate('/users', { user: null, setupRequired: true })).toBe('/setup');
  });

  it('closes the setup assistant once setup is done', async () => {
    expect(await navigate('/setup', { user: currentUser(), setupRequired: false })).toBe('/');
  });

  it('sends signed-out visitors to sign in and back', async () => {
    expect(await navigate('/projects', { user: null, setupRequired: false })).toBe(
      '/sign-in?returnUrl=%2Fprojects',
    );
  });

  it('sends signed-out visitors of the overview to sign in without a return address', async () => {
    expect(await navigate('/', { user: null, setupRequired: false })).toBe('/sign-in');
  });

  it('opens the overview to signed-in users', async () => {
    expect(
      await navigate('/', { user: currentUser({ isAdmin: false }), setupRequired: false }),
    ).toBe('/');
  });

  it('sends signed-in users away from the sign-in page', async () => {
    expect(await navigate('/sign-in', { user: currentUser(), setupRequired: false })).toBe('/');
  });

  it('keeps other users out of admin pages', async () => {
    expect(
      await navigate('/users', { user: currentUser({ isAdmin: false }), setupRequired: false }),
    ).toBe('/');
    expect(TestBed.inject(ToastService).toasts()).toEqual([
      expect.objectContaining({ message: 'Only admins can open the settings.', tone: 'error' }),
    ]);
  });

  it('lets admins into admin pages', async () => {
    expect(await navigate('/users', { user: currentUser(), setupRequired: false })).toBe('/users');
  });
});
