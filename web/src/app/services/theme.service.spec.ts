import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { currentUser } from '../testing/fixtures';
import { loadSession } from '../testing/session';
import { THEME_KEY, ThemeService } from './theme.service';

describe('ThemeService', () => {
  let http: HttpTestingController;
  let systemDark: boolean;
  let listeners: ((event: MediaQueryListEvent) => void)[];

  function create(): ThemeService {
    const service = TestBed.inject(ThemeService);
    TestBed.tick();
    return service;
  }

  const shown = () => document.documentElement.getAttribute('data-theme');

  /** The device switches between light and dark. */
  function setSystemDark(dark: boolean): void {
    systemDark = dark;
    listeners.forEach((listener) => listener({ matches: dark } as MediaQueryListEvent));
    TestBed.tick();
  }

  beforeEach(() => {
    localStorage.clear();
    document.documentElement.removeAttribute('data-theme');
    systemDark = false;
    listeners = [];
    vi.stubGlobal('matchMedia', (query: string) => ({
      media: query,
      get matches() {
        return systemDark;
      },
      addEventListener: (_: string, listener: (event: MediaQueryListEvent) => void) =>
        listeners.push(listener),
      removeEventListener: () => undefined,
    }));
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    vi.unstubAllGlobals();
  });

  it('follows the device by default', () => {
    const service = create();

    expect(service.theme()).toBe('system');
    expect(shown()).toBe('light');
    setSystemDark(true);
    expect(shown()).toBe('dark');
  });

  it('starts from the theme this browser kept', () => {
    localStorage.setItem(THEME_KEY, 'dark');

    expect(create().theme()).toBe('dark');
    expect(shown()).toBe('dark');
  });

  it('takes the signed-in user’s theme, which wins over the kept one', async () => {
    localStorage.setItem(THEME_KEY, 'dark');
    const service = create();

    await loadSession(http, currentUser({ theme: 'light' }));
    TestBed.tick();

    expect(service.theme()).toBe('light');
    expect(shown()).toBe('light');
    expect(localStorage.getItem(THEME_KEY)).toBe('light');
  });

  it('saves a new theme for the signed-in user and keeps a copy', async () => {
    const service = create();
    await loadSession(http, currentUser());

    const saving = service.set('dark');
    TestBed.tick();
    expect(shown()).toBe('dark'); // shown before the server answers
    const request = http.expectOne('/api/auth/preferences');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ theme: 'dark' });
    request.flush(currentUser({ theme: 'dark' }));
    await saving;
    TestBed.tick();

    expect(service.theme()).toBe('dark');
    expect(localStorage.getItem(THEME_KEY)).toBe('dark');
    setSystemDark(false);
    expect(shown()).toBe('dark'); // no longer follows the device
  });

  it('goes back to the previous theme when saving fails', async () => {
    const service = create();
    await loadSession(http, currentUser({ theme: 'light' }));
    TestBed.tick();

    const saving = service.set('dark');
    http
      .expectOne('/api/auth/preferences')
      .flush(null, { status: 500, statusText: 'Server Error' });

    await expect(saving).rejects.toBeTruthy();
    TestBed.tick();
    expect(service.theme()).toBe('light');
    expect(shown()).toBe('light');
  });

  it('only keeps the theme in this browser while signed out', async () => {
    const service = create();

    await service.set('dark');
    TestBed.tick();

    expect(shown()).toBe('dark');
    expect(localStorage.getItem(THEME_KEY)).toBe('dark');
  });
});
