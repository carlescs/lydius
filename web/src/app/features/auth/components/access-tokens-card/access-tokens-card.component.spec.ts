import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { CurrentUser } from '../../../../models/session.model';
import { clickDialogButton } from '../../../../testing/dialogs';
import { loadSession } from '../../../../testing/session';
import { AccessToken, AccessTokens } from '../../models/access-token.model';
import { AccessTokensCardComponent } from './access-tokens-card.component';
import { toastMessages } from '../../../../testing/toasts';

describe('AccessTokensCardComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<AccessTokensCardComponent>;
  let element: HTMLElement;

  const claude: AccessToken = {
    id: 'tok-1',
    name: 'Claude Code',
    hint: 'a1B2',
    createdAt: '2026-12-01T00:00:00Z',
    expiresAt: null,
    lastUsedAt: null,
  };

  function tokens(overrides: Partial<AccessTokens> = {}): AccessTokens {
    return { mcpEnabled: true, mcpUrl: 'https://lydius.example.com/mcp', tokens: [], ...overrides };
  }

  async function render(data: AccessTokens): Promise<void> {
    fixture = TestBed.createComponent(AccessTokensCardComponent);
    element = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/auth/tokens').flush(data);
    await fixture.whenStable();
  }

  async function settle(): Promise<void> {
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
  }

  function button(text: string): HTMLButtonElement {
    return [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(text))!;
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [AccessTokensCardComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('shows nothing while MCP is off and the user has no tokens', async () => {
    await render(tokens({ mcpEnabled: false }));

    expect(element.querySelector('section')).toBeNull();
  });

  it('lists the tokens without their values', async () => {
    await render(tokens({ tokens: [claude] }));

    const item = element.querySelector('li')?.textContent;
    expect(item).toContain('Claude Code');
    expect(item).toContain('…a1B2');
    expect(item).toContain('does not expire');
    expect(item).toContain('never used');
  });

  it('makes a token and shows it once with the Claude Code command', async () => {
    await render(tokens());
    const name = element.querySelector<HTMLInputElement>('input[formcontrolname="name"]')!;
    name.value = ' Claude Code ';
    name.dispatchEvent(new Event('input'));
    const lifetime = element.querySelector<HTMLSelectElement>(
      'select[formcontrolname="lifetime"]',
    )!;
    lifetime.value = 'never';
    lifetime.dispatchEvent(new Event('change'));

    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await settle();
    const create = http.expectOne({ method: 'POST', url: '/api/auth/tokens' });
    expect(create.request.body).toEqual({ name: 'Claude Code', expiresInDays: null });
    create.flush({ token: claude, value: 'lydp_secret-value' });
    await settle();
    http.expectOne('/api/auth/tokens').flush(tokens({ tokens: [claude] }));
    await settle();

    expect(
      element.querySelector<HTMLInputElement>('input[aria-label="New access token"]')?.value,
    ).toBe('lydp_secret-value');
    expect(
      element.querySelector<HTMLTextAreaElement>('textarea[aria-label="Claude Code command"]')
        ?.value,
    ).toBe(
      'claude mcp add --transport http lydius https://lydius.example.com/mcp --header "Authorization: Bearer lydp_secret-value"',
    );

    button('Done').click();
    await settle();
    expect(element.textContent).not.toContain('lydp_secret-value');
  });

  it('sends the chosen lifetime in days', async () => {
    await render(tokens());

    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await settle();

    expect(http.expectOne({ method: 'POST', url: '/api/auth/tokens' }).request.body).toEqual({
      name: '',
      expiresInDays: 90,
    });
  });

  it('revokes a token only after confirmation', async () => {
    await render(tokens({ tokens: [claude] }));

    button('Revoke').click();
    await clickDialogButton('Cancel');
    http.expectNone({ method: 'DELETE' });

    button('Revoke').click();
    await clickDialogButton('Revoke token');
    http.expectOne({ method: 'DELETE', url: '/api/auth/tokens/tok-1' }).flush(null);
    await settle();

    expect(toastMessages()).toContain('revoked');
    http.expectOne('/api/auth/tokens').flush(tokens());
  });

  it('keeps the list while MCP is off, without the form, and points admins to the setting', async () => {
    const admin: CurrentUser = {
      id: 'u1',
      userName: 'admin',
      displayName: null,
      isAdmin: true,
    } as CurrentUser;
    await loadSession(http, admin);

    await render(tokens({ mcpEnabled: false, tokens: [claude] }));

    expect(element.querySelector('li')?.textContent).toContain('Claude Code');
    expect(element.querySelector('form')).toBeNull();
    expect(element.textContent).toContain('turned off');
    expect(element.querySelector('a[href="/settings/server"]')).not.toBeNull();
  });

  it('says why a token could not be made', async () => {
    await render(tokens());

    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await settle();
    http
      .expectOne({ method: 'POST', url: '/api/auth/tokens' })
      .flush({ detail: 'You have 20 tokens already.' }, { status: 409, statusText: 'Conflict' });
    await settle();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('20 tokens');
  });
});
