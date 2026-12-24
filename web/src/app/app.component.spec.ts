import { Dialog } from '@angular/cdk/dialog';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { AppComponent } from './app.component';
import { currentUser } from './testing/fixtures';
import { FakeSwUpdate, provideFakeSwUpdate } from './testing/service-worker';
import { loadSession } from './testing/session';

describe('AppComponent', () => {
  let http: HttpTestingController;
  let updates: FakeSwUpdate;

  beforeEach(() => {
    updates = new FakeSwUpdate();
    TestBed.configureTestingModule({
      imports: [AppComponent],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideFakeSwUpdate(updates),
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  /** Renders the app; a signed-in user also gets the sidebar, which asks for the server's version. */
  async function render(signedIn = false): Promise<HTMLElement> {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
    TestBed.tick();
    if (signedIn) http.expectOne('/api/info').flush({ name: 'Lydius', version: '1.2.3' });
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('shows only a loading sign until the session is known', async () => {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('app-brand')).toBeNull();
    expect(element.querySelector('app-header')).toBeNull();
    expect(element.querySelector('app-sidebar')).toBeNull();
    expect(element.querySelector('router-outlet')).toBeNull();
    expect(element.querySelector('[data-testid="app-loading"]')?.textContent).toContain(
      'Loading Lydius…',
    );
  });

  it('gives pages the width of a wide screen, but settings', async () => {
    await loadSession(http, currentUser());
    const element = await render(true);
    const router = TestBed.inject(Router);
    router.resetConfig([{ path: '**', children: [] }]);
    const wide = () => element.querySelector('main')!.classList.contains('2xl:max-w-[100rem]');

    await router.navigateByUrl('/projects/p1/issues');
    TestBed.tick();
    expect(wide()).toBe(true);
    await router.navigateByUrl('/settings/rules');
    TestBed.tick();
    expect(wide()).toBe(false);
  });

  it('gives signed-in users the header, sidebar and a router outlet', async () => {
    await loadSession(http, currentUser());
    const element = await render(true);

    expect(element.querySelector('app-header')).toBeTruthy();
    expect(element.querySelector('app-sidebar')).toBeTruthy();
    expect(element.querySelector('router-outlet')).toBeTruthy();
  });

  it('shows signed-out visitors only the brand', async () => {
    await loadSession(http, null);
    const element = await render();

    expect(element.querySelector('app-header')).toBeNull();
    expect(element.querySelector('app-sidebar')).toBeNull();
    expect(element.querySelector('app-brand')).toBeTruthy();
    expect(element.querySelector('router-outlet')).toBeTruthy();
  });

  it('offers a reload once a new version is ready', async () => {
    await loadSession(http, currentUser());
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/info').flush({ name: 'Lydius', version: '1.2.3' });
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).not.toContain('new version');

    updates.announceNewVersion();
    await fixture.whenStable();

    const banner = [...element.querySelectorAll('[role="status"]')].find((e) =>
      e.textContent?.includes('A new version of Lydius is available.'),
    );
    expect(banner?.querySelector('button')?.textContent).toContain('Reload');
  });

  it('lets keyboard users skip to the page', async () => {
    await loadSession(http, currentUser());
    const element = await render(true);
    document.body.appendChild(element);

    const skip = element.querySelector<HTMLAnchorElement>('a[href="#main"]')!;
    expect(skip.textContent).toContain('Skip to main content');
    skip.click();
    expect(document.activeElement?.id).toBe('main');
    element.remove();
  });

  it('opens the search with Ctrl+K, also from a field', async () => {
    await loadSession(http, currentUser());
    await render(true);
    const field = document.body.appendChild(document.createElement('input'));

    field.dispatchEvent(new KeyboardEvent('keydown', { key: 'k', ctrlKey: true, bubbles: true }));
    await vi.waitFor(() => {
      TestBed.tick();
      expect(document.querySelector('.cdk-dialog-container [role="combobox"]')).not.toBeNull();
    });
    http.expectOne('/api/projects').flush([]);
    TestBed.inject(Dialog).closeAll();
    field.remove();
  });

  it('lists the keyboard shortcuts on ?', async () => {
    await loadSession(http, currentUser());
    await render(true);

    document.body.dispatchEvent(new KeyboardEvent('keydown', { key: '?', bubbles: true }));
    document.body.dispatchEvent(new KeyboardEvent('keydown', { key: '?', bubbles: true }));
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();

    const dialogs = document.querySelectorAll('.cdk-dialog-container');
    expect(dialogs).toHaveLength(1);
    expect(dialogs[0].textContent).toContain('Keyboard shortcuts');
    expect(dialogs[0].textContent).toContain('Show these shortcuts');
    // No page here offers j/k, so the dialog leaves them out.
    expect(dialogs[0].textContent).not.toContain('Next finding');
    TestBed.inject(Dialog).closeAll();
  });
});
