import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { clickDialogButton } from '../../../../testing/dialogs';
import { ExternalLogin, OidcProviderButton } from '../../models/external-login.model';
import { ExternalLoginsService } from '../../services/external-logins.service';
import { ConnectedAccountsCardComponent } from './connected-accounts-card.component';

describe('ConnectedAccountsCardComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<ConnectedAccountsCardComponent>;
  let element: HTMLElement;

  const corp: OidcProviderButton = { id: 'p1', name: 'Corp SSO' };
  const other: OidcProviderButton = { id: 'p2', name: 'Other' };
  const login: ExternalLogin = {
    providerId: 'p1',
    providerName: 'Corp SSO',
    email: 'ada@example.test',
    createdAt: '2026-12-01T00:00:00Z',
    lastUsedAt: null,
  };

  async function render(
    providers: OidcProviderButton[],
    logins: ExternalLogin[],
    inputs: Record<string, string> = {},
  ): Promise<void> {
    fixture = TestBed.createComponent(ConnectedAccountsCardComponent);
    for (const [name, value] of Object.entries(inputs)) {
      fixture.componentRef.setInput(name, value);
    }
    element = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/auth/oidc/providers').flush(providers);
    http.expectOne('/api/auth/external-logins').flush(logins);
    await fixture.whenStable();
  }

  function button(text: string): HTMLButtonElement {
    return [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(text))!;
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [ConnectedAccountsCardComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('stays hidden while no provider is set up', async () => {
    await render([], []);

    expect(element.querySelector('section')).toBeNull();
  });

  it('lists connections and offers the providers not connected yet', async () => {
    await render([corp, other], [login], { oidcConnected: 'p1' });

    expect(element.querySelector('li')?.textContent).toContain('ada@example.test');
    expect(button('Connect Other')).toBeDefined();
    expect(button('Connect Corp SSO')).toBeUndefined();
    expect(element.querySelector('[role="status"]')?.textContent).toContain(
      'Connected to Corp SSO',
    );
  });

  it('leaves for the provider to connect an account', async () => {
    const leave = vi
      .spyOn(TestBed.inject(ExternalLoginsService), 'leave')
      .mockImplementation(() => {});
    await render([corp], []);

    button('Connect Corp SSO').click();
    http
      .expectOne('/api/auth/oidc/p1/connect')
      .flush({ authorizationUrl: 'https://idp/authorize' });
    await fixture.whenStable();

    expect(leave).toHaveBeenCalledWith('https://idp/authorize');
  });

  it('says why connecting failed', async () => {
    await render([corp], [], { oidcError: 'connected-to-other' });

    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'already connected to another Lydius user',
    );
  });

  it('disconnects after confirming and shows why the server refused', async () => {
    await render([corp], [login]);

    button('Disconnect').click();
    await clickDialogButton('Disconnect');
    http
      .expectOne({ method: 'DELETE', url: '/api/auth/external-logins/p1' })
      .flush(
        { detail: 'This is the only way you can sign in.' },
        { status: 409, statusText: 'Conflict' },
      );
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('the only way');
  });
});
