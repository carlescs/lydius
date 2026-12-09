import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { clickDialogButton, openDialog } from '../../../../testing/dialogs';
import { OidcProvider, OidcProviders } from '../../models/oidc-provider.model';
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

  async function render(providers: OidcProvider[]): Promise<void> {
    fixture = TestBed.createComponent(SignInSettingsPageComponent);
    element = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/admin/oidc-providers').flush({ redirectUri, providers } as OidcProviders);
    await fixture.whenStable();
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
