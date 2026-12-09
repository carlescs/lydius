import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { clickDialogButton, openDialog } from '../../../../testing/dialogs';
import { OidcProvider, OidcProviders } from '../../models/oidc-provider.model';
import { ServerSettings } from '../../models/server-settings.model';
import { SignInSettingsPageComponent } from './sign-in-settings-page.component';

describe('SignInSettingsPageComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<SignInSettingsPageComponent>;
  let element: HTMLElement;

  const corp: OidcProvider = {
    id: 'p1',
    name: 'Corp SSO',
    authority: 'https://login.example.test/realm',
    clientId: 'lydius',
    hasClientSecret: true,
    scopes: 'openid profile email',
    enabled: true,
    autoCreateUsers: false,
    createdAt: '2026-12-01T00:00:00Z',
    connectedUsers: 3,
  };
  const redirectUri = 'https://lydius.example.test/api/auth/oidc/callback';

  async function render(providers: OidcProvider[], passkeysEnabled = true): Promise<void> {
    fixture = TestBed.createComponent(SignInSettingsPageComponent);
    element = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/admin/oidc-providers').flush({ redirectUri, providers } as OidcProviders);
    http.expectOne('/api/admin/settings').flush(settings(passkeysEnabled));
    await fixture.whenStable();
  }

  function settings(passkeysEnabled: boolean): Partial<ServerSettings> {
    return { mcpEnabled: false, passkeysEnabled };
  }

  function passkeysCheckbox(): HTMLInputElement {
    return element.querySelector<HTMLInputElement>(
      'section[aria-labelledby="passkeys-title"] input',
    )!;
  }

  function button(text: string): HTMLButtonElement {
    return [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(text))!;
  }

  async function settle(): Promise<void> {
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
  }

  function fill(dialog: HTMLElement, name: string, value: string): void {
    const input = dialog.querySelector<HTMLInputElement>(`input[formcontrolname="${name}"]`)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [SignInSettingsPageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('turns passkeys off only after confirmation, and on again', async () => {
    await render([]);
    expect(passkeysCheckbox().checked).toBe(true);

    passkeysCheckbox().click();
    await clickDialogButton('Cancel');
    http.expectNone({ method: 'PATCH' });
    expect(passkeysCheckbox().checked).toBe(true);

    passkeysCheckbox().click();
    await clickDialogButton('Turn passkeys off');
    const off = http.expectOne({ method: 'PATCH', url: '/api/admin/settings' });
    expect(off.request.body).toEqual({ passkeysEnabled: false });
    off.flush(settings(false));
    await settle();
    expect(element.querySelector('[role="status"]')?.textContent).toContain('Passkeys are off');
    expect(element.textContent).toContain('sign in with passwords.');

    passkeysCheckbox().click();
    await settle();
    const on = http.expectOne({ method: 'PATCH', url: '/api/admin/settings' });
    expect(on.request.body).toEqual({ passkeysEnabled: true });
    on.flush(settings(true));
    await settle();
    expect(passkeysCheckbox().checked).toBe(true);
    expect(element.querySelector('[role="status"]')?.textContent).toContain('Passkeys are on');
  });

  it('shows the redirect URI and the providers', async () => {
    await render([corp]);

    expect(element.textContent).toContain(redirectUri);
    const row = element.querySelector('tbody tr')!;
    expect(row.textContent).toContain('Corp SSO');
    expect(row.textContent).toContain('Connected users only');
    expect(row.textContent).toContain('3');
  });

  it('adds a provider', async () => {
    await render([]);

    button('Add provider').click();
    const dialog = await openDialog();
    expect(dialog.textContent).toContain(redirectUri);
    fill(dialog, 'name', ' Corp SSO ');
    fill(dialog, 'authority', 'https://login.example.test/realm');
    fill(dialog, 'clientId', 'lydius');
    fill(dialog, 'clientSecret', 'a-secret');
    await clickDialogButton('Add provider');
    const request = http.expectOne({ method: 'POST', url: '/api/admin/oidc-providers' });
    expect(request.request.body).toEqual({
      name: 'Corp SSO',
      authority: 'https://login.example.test/realm',
      clientId: 'lydius',
      clientSecret: 'a-secret',
      scopes: 'openid profile email',
      enabled: true,
      autoCreateUsers: true,
    });
    request.flush(corp);
    await settle();

    expect(element.querySelector('[role="status"]')?.textContent).toContain('Added Corp SSO');
    http.expectOne('/api/admin/oidc-providers').flush({ redirectUri, providers: [corp] });
  });

  it('keeps the stored secret when editing without a new one', async () => {
    await render([corp]);

    button('Edit').click();
    const dialog = await openDialog();
    fill(dialog, 'name', 'Corporate');
    await clickDialogButton('Save');
    const request = http.expectOne({ method: 'PATCH', url: '/api/admin/oidc-providers/p1' });
    expect(request.request.body.name).toBe('Corporate');
    expect('clientSecret' in request.request.body).toBe(false);
    request.flush({ ...corp, name: 'Corporate' });
    await settle();
    http.expectOne('/api/admin/oidc-providers').flush({ redirectUri, providers: [corp] });
  });

  it('shows why the server refused a provider', async () => {
    await render([]);

    button('Add provider').click();
    const dialog = await openDialog();
    fill(dialog, 'name', 'Broken');
    fill(dialog, 'authority', 'https://nowhere.example.test');
    fill(dialog, 'clientId', 'lydius');
    await clickDialogButton('Add provider');
    http
      .expectOne({ method: 'POST', url: '/api/admin/oidc-providers' })
      .flush(
        { errors: { authority: ['Lydius could not read the discovery document.'] } },
        { status: 400, statusText: 'Bad Request' },
      );
    await settle();

    expect(dialog.querySelector('[role="alert"]')?.textContent).toContain('discovery document');
    await clickDialogButton('Cancel');
  });

  it('warns about connected users before deleting', async () => {
    await render([corp]);

    button('Delete').click();
    const dialog = await openDialog();
    expect(dialog.textContent).toContain('3 user(s) are connected');
    await clickDialogButton('Delete provider');
    http.expectOne({ method: 'DELETE', url: '/api/admin/oidc-providers/p1' }).flush(null);
    await settle();

    expect(element.querySelector('[role="status"]')?.textContent).toContain('Deleted Corp SSO');
    http.expectOne('/api/admin/oidc-providers').flush({ redirectUri, providers: [] });
  });
});
