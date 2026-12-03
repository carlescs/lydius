import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../services/auth.service';
import { currentUser } from '../testing/fixtures';
import { loadSession } from '../testing/session';
import { sessionExpiredInterceptor } from './session-expired.interceptor';

@Component({ template: '' })
class BlankComponent {}

describe('sessionExpiredInterceptor', () => {
  let http: HttpTestingController;
  let client: HttpClient;
  let router: Router;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([sessionExpiredInterceptor])),
        provideHttpClientTesting(),
        provideRouter([
          { path: 'sign-in', component: BlankComponent },
          { path: 'projects', component: BlankComponent },
        ]),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    client = TestBed.inject(HttpClient);
    router = TestBed.inject(Router);
    await loadSession(http, currentUser());
    await router.navigateByUrl('/projects');
  });

  afterEach(() => http.verify());

  async function respond(url: string, status: number): Promise<void> {
    const request = firstValueFrom(client.get(url)).catch(() => undefined);
    http.expectOne(url).flush(null, { status, statusText: 'Error' });
    await request;
    await new Promise((resolve) => setTimeout(resolve));
  }

  it('signs the user out and sends them to sign in when the API rejects the session', async () => {
    await respond('/api/projects', 401);

    expect(TestBed.inject(AuthService).user()).toBeNull();
    expect(router.url).toBe('/sign-in?returnUrl=%2Fprojects');
  });

  it('leaves other errors alone', async () => {
    await respond('/api/projects', 403);

    expect(TestBed.inject(AuthService).user()).not.toBeNull();
    expect(router.url).toBe('/projects');
  });

  it('leaves the sign-in endpoints to answer for themselves', async () => {
    await respond('/api/auth/password', 401);

    expect(TestBed.inject(AuthService).user()).not.toBeNull();
    expect(router.url).toBe('/projects');
  });
});
