import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthService } from '../../../../services/auth.service';
import { currentUser } from '../../../../testing/fixtures';
import { FakeWebAuthn, provideFakeWebAuthn } from '../../../../testing/webauthn';
import { OidcProviderButton } from '../../models/external-login.model';
import { ExternalLoginsService } from '../../services/external-logins.service';
import { SignInPageComponent } from './sign-in-page.component';

@Component({ template: '' })
class BlankComponent {}

/** The page, with its list of OpenID Connect providers and whether passkeys are on answered. */
function createPage(
  http: HttpTestingController,
  providers: OidcProviderButton[] = [],
  passkeysEnabled = true,
): ComponentFixture<SignInPageComponent> {
  const fixture = TestBed.createComponent(SignInPageComponent);
  fixture.detectChanges();
  TestBed.tick();
  http.expectOne('/api/auth/oidc/providers').flush(providers);
  http.expectOne('/api/auth/passkey/status').flush({ enabled: passkeysEnabled });
  return fixture;
}

describe('SignInPageComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<SignInPageComponent>;
  let element: HTMLElement;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [SignInPageComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: '**', component: BlankComponent }]),
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function signIn(returnUrl: string | undefined, status = 200): Promise<void> {
    fixture = createPage(http);
    fixture.componentRef.setInput('returnUrl', returnUrl);
    element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
    for (const [name, value] of [
      ['userName', ' ada '],
      ['password', 'secret password'],
    ]) {
      const input = element.querySelector<HTMLInputElement>(`input[formcontrolname="${name}"]`)!;
      input.value = value;
      input.dispatchEvent(new Event('input'));
    }
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    const request = http.expectOne('/api/auth/sign-in');
    expect(request.request.body).toEqual({ userName: 'ada', password: 'secret password' });
    if (status === 200) {
      request.flush(currentUser());
    } else {
      request.flush(
        { detail: 'Wrong user name or password.' },
        { status, statusText: 'Unauthorized' },
      );
    }
    await fixture.whenStable();
  }

  it('signs in and returns to the page that asked for it', async () => {
    await signIn('/users');

    expect(TestBed.inject(Router).url).toBe('/users');
    expect(TestBed.inject(AuthService).user()?.userName).toBe('ada');
  });

  it('never follows a return URL off the site', async () => {
    await signIn('//evil.example/');

    expect(TestBed.inject(Router).url).toBe('/');
  });

  it('shows the error and clears the password when sign-in fails', async () => {
    await signIn(undefined, 401);

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Wrong user name');
    expect(
      element.querySelector<HTMLInputElement>('input[formcontrolname="password"]')?.value,
    ).toBe('');
  });

  it('signs in with an OpenID Connect provider by leaving for its page', async () => {
    const leave = vi
      .spyOn(TestBed.inject(ExternalLoginsService), 'leave')
      .mockImplementation(() => {});
    fixture = createPage(http, [{ id: 'p1', name: 'Corp SSO' }]);
    fixture.componentRef.setInput('returnUrl', '/projects');
    element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();

    const button = [...element.querySelectorAll('button')].find((b) =>
      b.textContent?.includes('Sign in with Corp SSO'),
    )!;
    button.click();
    const start = http.expectOne('/api/auth/oidc/p1/sign-in');
    expect(start.request.body).toEqual({ returnUrl: '/projects' });
    start.flush({ authorizationUrl: 'https://idp.example/authorize?x=1' });
    await fixture.whenStable();

    expect(leave).toHaveBeenCalledWith('https://idp.example/authorize?x=1');
  });

  it('says why a sign-in with a provider failed', async () => {
    fixture = createPage(http);
    fixture.componentRef.setInput('oidcError', 'name-taken');
    element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'A Lydius user with this name already exists',
    );
  });

  it('offers no passkey button when the browser cannot use passkeys', async () => {
    fixture = createPage(http);
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).textContent).not.toContain('passkey');
  });
});

describe('SignInPageComponent with passkeys', () => {
  let http: HttpTestingController;
  let webAuthn: FakeWebAuthn;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [SignInPageComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: '**', component: BlankComponent }]),
        provideFakeWebAuthn(),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    webAuthn = TestBed.inject(FakeWebAuthn);
  });

  afterEach(() => http.verify());

  const requestOptions = { challenge: 'abc', rpId: 'localhost' };

  async function render(
    returnUrl?: string,
    passkeysEnabled = true,
  ): Promise<ComponentFixture<SignInPageComponent>> {
    const fixture = createPage(http, [], passkeysEnabled);
    fixture.componentRef.setInput('returnUrl', returnUrl);
    await fixture.whenStable();
    return fixture;
  }

  function passkeyButton(fixture: ComponentFixture<SignInPageComponent>): HTMLButtonElement {
    return [...(fixture.nativeElement as HTMLElement).querySelectorAll('button')].find((b) =>
      b.textContent?.includes('passkey'),
    )!;
  }

  async function settle(fixture: ComponentFixture<SignInPageComponent>): Promise<void> {
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();
  }

  it('offers no passkeys when an admin turned them off', async () => {
    webAuthn.hasAutofill = true;
    const fixture = await render(undefined, false);
    await settle(fixture);

    expect(passkeyButton(fixture)).toBeUndefined();
    expect(webAuthn.requests).toEqual([]);
    http.expectNone('/api/auth/passkey/options');
    expect(
      (fixture.nativeElement as HTMLElement)
        .querySelector('input[formcontrolname="userName"]')
        ?.getAttribute('autocomplete'),
    ).toBe('username');
  });

  it('signs in with a passkey and returns to the page that asked for it', async () => {
    const fixture = await render('/projects');

    passkeyButton(fixture).click();
    await settle(fixture);
    http.expectOne('/api/auth/passkey/options').flush(requestOptions);
    await settle(fixture);
    const signIn = http.expectOne('/api/auth/passkey/sign-in');
    expect(signIn.request.body).toEqual(webAuthn.credential);
    signIn.flush(currentUser());
    await settle(fixture);

    expect(webAuthn.requests[0].options).toEqual(requestOptions);
    expect(TestBed.inject(Router).url).toBe('/projects');
    expect(TestBed.inject(AuthService).user()?.userName).toBe('ada');
  });

  it('stays on the page without an error when the user cancels', async () => {
    webAuthn.credential = null;
    const fixture = await render();

    passkeyButton(fixture).click();
    await settle(fixture);
    http.expectOne('/api/auth/passkey/options').flush(requestOptions);
    await settle(fixture);

    http.expectNone('/api/auth/passkey/sign-in');
    expect((fixture.nativeElement as HTMLElement).querySelector('[role="alert"]')).toBeNull();
    expect(passkeyButton(fixture).disabled).toBe(false);
  });

  it('shows why the server refused the passkey', async () => {
    const fixture = await render();

    passkeyButton(fixture).click();
    await settle(fixture);
    http.expectOne('/api/auth/passkey/options').flush(requestOptions);
    await settle(fixture);
    http
      .expectOne('/api/auth/passkey/sign-in')
      .flush(
        { detail: 'This passkey is not registered on this server.' },
        { status: 401, statusText: 'Unauthorized' },
      );
    await settle(fixture);

    expect(
      (fixture.nativeElement as HTMLElement).querySelector('[role="alert"]')?.textContent,
    ).toContain('not registered');
  });

  it('offers passkeys in autofill and stops when the user picks another way', async () => {
    webAuthn.hasAutofill = true;
    const fixture = await render();
    await settle(fixture);
    http.expectOne('/api/auth/passkey/options').flush(requestOptions);
    await settle(fixture);

    const autofill = webAuthn.requests[0];
    expect(autofill.autofill).toBe(true);
    expect(autofill.signal?.aborted).toBe(false);

    passkeyButton(fixture).click();
    await settle(fixture);

    expect(autofill.signal?.aborted).toBe(true);
    http.expectOne('/api/auth/passkey/options').flush(requestOptions);
    await settle(fixture);
    http.expectOne('/api/auth/passkey/sign-in').flush(currentUser());
    await settle(fixture);
  });

  it('renews the autofill challenge before the server lets it expire', async () => {
    vi.useFakeTimers();
    try {
      webAuthn.hasAutofill = true;
      const fixture = createPage(http);
      fixture.detectChanges();
      TestBed.tick();
      await vi.advanceTimersByTimeAsync(0);
      http.expectOne('/api/auth/passkey/options').flush(requestOptions);
      await vi.advanceTimersByTimeAsync(0);
      const first = webAuthn.requests[0];

      await vi.advanceTimersByTimeAsync(4 * 60 * 1000);

      expect(first.signal?.aborted).toBe(true);
      http.expectOne('/api/auth/passkey/options').flush({ ...requestOptions, challenge: 'new' });
      await vi.advanceTimersByTimeAsync(0);
      expect(webAuthn.requests[1].options).toEqual({ ...requestOptions, challenge: 'new' });
      expect(webAuthn.requests[1].signal?.aborted).toBe(false);

      webAuthn.pickFromAutofill();
      await vi.advanceTimersByTimeAsync(0);
      http.expectOne('/api/auth/passkey/sign-in').flush(currentUser());
      await vi.advanceTimersByTimeAsync(0);
      fixture.destroy();
    } finally {
      vi.useRealTimers();
    }
  });

  it('says so and offers passkeys again when a picked passkey answered an expired challenge', async () => {
    webAuthn.hasAutofill = true;
    const fixture = await render();
    await settle(fixture);
    http.expectOne('/api/auth/passkey/options').flush(requestOptions);
    await settle(fixture);

    webAuthn.pickFromAutofill();
    await settle(fixture);
    http
      .expectOne('/api/auth/passkey/sign-in')
      .flush(
        { detail: 'The passkey request expired or was already used. Try again.' },
        { status: 400, statusText: 'Bad Request' },
      );
    await settle(fixture);

    await settle(fixture);
    expect(
      (fixture.nativeElement as HTMLElement).querySelector('[role="alert"]')?.textContent,
    ).toContain('expired');
    http.expectOne('/api/auth/passkey/options').flush(requestOptions);
    await settle(fixture);
    expect(webAuthn.requests).toHaveLength(2);
    expect(webAuthn.requests[1].autofill).toBe(true);
    fixture.destroy();
  });

  it('offers passkeys in autofill again after the user cancels the passkey dialog', async () => {
    webAuthn.hasAutofill = true;
    webAuthn.credential = null;
    const fixture = await render();
    await settle(fixture);
    http.expectOne('/api/auth/passkey/options').flush(requestOptions);
    await settle(fixture);

    passkeyButton(fixture).click();
    await settle(fixture);
    http.expectOne('/api/auth/passkey/options').flush(requestOptions);
    await settle(fixture);

    http.expectOne('/api/auth/passkey/options').flush(requestOptions);
    await settle(fixture);
    expect(webAuthn.requests.map((r) => r.autofill)).toEqual([true, undefined, true]);
    expect(webAuthn.requests[2].signal?.aborted).toBe(false);
    fixture.destroy();
  });

  it('keeps quiet when the autofill request fails in the background', async () => {
    webAuthn.hasAutofill = true;
    const fixture = await render();
    await settle(fixture);
    http
      .expectOne('/api/auth/passkey/options')
      .flush(null, { status: 429, statusText: 'Too Many Requests' });
    await settle(fixture);

    expect((fixture.nativeElement as HTMLElement).querySelector('[role="alert"]')).toBeNull();
  });
});
