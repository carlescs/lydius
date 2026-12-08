import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { CUSTOM_ELEMENTS_SCHEMA } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ReactiveFormsModule } from '@angular/forms';
import { CurrentUser } from '../../../../models/session.model';
import { currentUser } from '../../../../testing/fixtures';
import { loadSession } from '../../../../testing/session';
import { AccountPageComponent } from './account-page.component';

describe('AccountPageComponent', () => {
  let http: HttpTestingController;

  async function render(user: CurrentUser): Promise<HTMLElement> {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    // The cards have specs of their own; here they stay empty elements.
    TestBed.overrideComponent(AccountPageComponent, {
      set: { imports: [ReactiveFormsModule], schemas: [CUSTOM_ELEMENTS_SCHEMA] },
    });
    http = TestBed.inject(HttpTestingController);
    await loadSession(http, user);
    const fixture = TestBed.createComponent(AccountPageComponent);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  afterEach(() => http.verify());

  it('groups the cards under profile, preferences and sign-in headings', async () => {
    const element = await render(currentUser());

    expect([...element.querySelectorAll('h2')].map((h) => h.textContent?.trim())).toEqual([
      'Profile',
      'Preferences',
      'Sign-in and access',
    ]);
    expect(
      element.querySelector('[aria-labelledby="preferences-title"] app-appearance-card'),
    ).not.toBeNull();
    expect(
      element.querySelector('[aria-labelledby="security-title"] app-passkeys-card'),
    ).not.toBeNull();
  });

  it('shows the display name with its initials, the user name and the role', async () => {
    const element = await render(currentUser({ displayName: 'Ada Lovelace', isAdmin: false }));
    const profile = element.querySelector('[aria-labelledby="profile-title"]')!;

    expect(profile.querySelector('[aria-hidden="true"]')?.textContent?.trim()).toBe('AL');
    expect(profile.textContent).toContain('Ada Lovelace');
    expect(profile.textContent).toContain('ada');
    expect(profile.textContent).toContain('User');
  });

  it('falls back to the user name without a display name', async () => {
    const element = await render(currentUser({ displayName: null }));
    const profile = element.querySelector('[aria-labelledby="profile-title"]')!;

    expect(profile.querySelector('[aria-hidden="true"]')?.textContent?.trim()).toBe('AD');
    expect(profile.textContent).toContain('Admin');
  });
});
