import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { clickDialogButton } from '../../../../testing/dialogs';
import { FakeWebAuthn, provideFakeWebAuthn } from '../../../../testing/webauthn';
import { Passkey } from '../../models/passkey.model';
import { PasskeysCardComponent } from './passkeys-card.component';

describe('PasskeysCardComponent', () => {
  let http: HttpTestingController;
  let webAuthn: FakeWebAuthn;
  let fixture: ComponentFixture<PasskeysCardComponent>;
  let element: HTMLElement;

  const laptop: Passkey = {
    id: 'cred-1',
    name: 'Work laptop',
    createdAt: '2026-12-01T00:00:00Z',
    lastUsedAt: null,
    isBackedUp: true,
  };

  async function render(passkeys: Passkey[], enabled = true): Promise<void> {
    fixture = TestBed.createComponent(PasskeysCardComponent);
    element = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/auth/passkeys').flush(passkeys);
    http.expectOne('/api/auth/passkey/status').flush({ enabled });
    await fixture.whenStable();
  }

  /** Lets the card's promise chain finish (it may start a reload, which stays pending). */
  async function settle(): Promise<void> {
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
  }

  function button(text: string): HTMLButtonElement {
    return [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(text))!;
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [PasskeysCardComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideFakeWebAuthn()],
    });
    http = TestBed.inject(HttpTestingController);
    webAuthn = TestBed.inject(FakeWebAuthn);
  });

  afterEach(() => http.verify());

  it('lists the passkeys', async () => {
    await render([laptop]);

    expect(element.querySelector('li')?.textContent).toContain('Work laptop');
    expect(element.querySelector('li')?.textContent).toContain('never used');
    expect(element.querySelector('li')?.textContent).toContain('synced');
  });

  it('adds a passkey with the name given and reloads the list', async () => {
    await render([]);
    expect(element.textContent).toContain('no passkeys yet');
    const input = element.querySelector<HTMLInputElement>('input[formcontrolname="name"]')!;
    input.value = ' Phone ';
    input.dispatchEvent(new Event('input'));

    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await settle();
    http.expectOne('/api/auth/passkeys/options').flush({ challenge: 'abc' });
    await settle();
    const add = http.expectOne({ method: 'POST', url: '/api/auth/passkeys' });
    expect(add.request.body).toEqual({ name: 'Phone', credential: webAuthn.credential });
    add.flush({ ...laptop, name: 'Phone' });
    await settle();

    expect(webAuthn.requests[0].options).toEqual({ challenge: 'abc' });
    expect(element.querySelector('[role="status"]')?.textContent).toContain('Phone');
    http.expectOne('/api/auth/passkeys').flush([{ ...laptop, name: 'Phone' }]);
  });

  it('registers nothing when the user cancels the browser prompt', async () => {
    webAuthn.credential = null;
    await render([]);

    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await settle();
    http.expectOne('/api/auth/passkeys/options').flush({ challenge: 'abc' });
    await settle();

    http.expectNone({ method: 'POST', url: '/api/auth/passkeys' });
    expect(element.querySelector('[role="alert"]')).toBeNull();
  });

  it('removes a passkey only after confirmation', async () => {
    await render([laptop]);

    button('Remove').click();
    await clickDialogButton('Cancel');
    http.expectNone({ method: 'DELETE' });

    button('Remove').click();
    await clickDialogButton('Remove passkey');
    http.expectOne({ method: 'DELETE', url: '/api/auth/passkeys/cred-1' }).flush(null);
    await settle();

    expect(element.querySelector('[role="status"]')?.textContent).toContain('removed');
    http.expectOne('/api/auth/passkeys').flush([]);
  });

  it('offers only removing while an admin has turned passkeys off', async () => {
    await render([laptop], false);

    expect(element.querySelector('form')).toBeNull();
    expect(element.querySelector('[role="note"]')?.textContent).toContain('turned passkeys off');
    expect(button('Remove')).toBeDefined();
  });

  it('says so when the browser cannot create passkeys', async () => {
    webAuthn.isSupported = false;
    await render([]);

    expect(element.querySelector('form')).toBeNull();
    expect(element.textContent).toContain('cannot create passkeys');
  });

  it('says what the browser refused instead of a generic error', async () => {
    webAuthn.error = new DOMException('This is an invalid domain.', 'SecurityError');
    await render([]);

    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await settle();
    http.expectOne('/api/auth/passkeys/options').flush({ challenge: 'abc' });
    await settle();

    const alert = element.querySelector('[role="alert"]')?.textContent;
    expect(alert).toContain('This is an invalid domain.');
    expect(alert).toContain('host name');
  });
});
