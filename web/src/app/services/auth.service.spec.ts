import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { currentUser } from '../testing/fixtures';
import { AuthService } from './auth.service';

describe('AuthService', () => {
  let auth: AuthService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    auth = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('loads the session once and shares it', async () => {
    const first = auth.session();
    const second = auth.session();
    http.expectOne('/api/auth/session').flush({ user: currentUser(), setupRequired: false });

    expect(await first).toEqual(await second);
    expect(auth.user()?.userName).toBe('ada');
    expect(auth.isAdmin()).toBe(true);
    await auth.session();
    http.expectNone('/api/auth/session');
  });

  it('carries on signed out when the API is unreachable, and retries later', async () => {
    const session = auth.session();
    http.expectOne('/api/auth/session').flush(null, { status: 502, statusText: 'Bad Gateway' });

    expect(await session).toEqual({ user: null, setupRequired: false });
    auth.session();
    http.expectOne('/api/auth/session').flush({ user: null, setupRequired: true });
  });

  it('signs in and out', async () => {
    const signIn = auth.signIn('ada', 'secret');
    const request = http.expectOne('/api/auth/sign-in');
    expect(request.request.body).toEqual({ userName: 'ada', password: 'secret' });
    request.flush(currentUser({ isAdmin: false }));
    await signIn;
    expect(auth.user()?.isAdmin).toBe(false);

    const signOut = auth.signOut();
    http.expectOne('/api/auth/sign-out').flush(null, { status: 204, statusText: 'No Content' });
    await signOut;
    expect(auth.user()).toBeNull();
  });

  it('ends setup when the first admin is created', async () => {
    const session = auth.session();
    http.expectOne('/api/auth/session').flush({ user: null, setupRequired: true });
    await session;
    expect(auth.setupRequired()).toBe(true);

    const created = auth.createFirstAdmin({
      setupToken: 'T',
      userName: 'admin',
      displayName: null,
      password: 'pw',
    });
    http.expectOne('/api/setup/admin').flush(currentUser({ userName: 'admin' }));
    await created;

    expect(auth.setupRequired()).toBe(false);
    expect(auth.user()?.userName).toBe('admin');
  });
});
