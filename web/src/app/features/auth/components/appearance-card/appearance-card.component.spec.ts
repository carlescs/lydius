import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { currentUser } from '../../../../testing/fixtures';
import { loadSession } from '../../../../testing/session';
import { AppearanceCardComponent } from './appearance-card.component';

describe('AppearanceCardComponent', () => {
  let http: HttpTestingController;
  let element: HTMLElement;

  function button(label: string): HTMLButtonElement {
    return [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === label)!;
  }

  const pressed = (label: string) => button(label).getAttribute('aria-pressed') === 'true';

  beforeEach(async () => {
    localStorage.clear();
    TestBed.configureTestingModule({
      imports: [AppearanceCardComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    await loadSession(http, currentUser({ theme: 'light' }));
    const fixture = TestBed.createComponent(AppearanceCardComponent);
    element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  it('shows the user’s theme and saves a new one', async () => {
    expect(pressed('Light')).toBe(true);
    expect(pressed('System')).toBe(false);

    button('Dark').click();
    const request = http.expectOne('/api/auth/preferences');
    expect(request.request.body).toEqual({ theme: 'dark' });
    request.flush(currentUser({ theme: 'dark' }));
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();

    expect(pressed('Dark')).toBe(true);
    expect(document.documentElement.getAttribute('data-theme')).toBe('dark');
  });

  it('says so when the theme cannot be saved, and keeps the old one', async () => {
    button('Dark').click();
    http
      .expectOne('/api/auth/preferences')
      .flush(
        { errors: { theme: ['One of system, light, dark is required.'] } },
        { status: 400, statusText: 'Bad Request' },
      );
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('One of system');
    expect(pressed('Light')).toBe(true);
  });
});
