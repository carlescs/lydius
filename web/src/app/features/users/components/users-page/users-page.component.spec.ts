import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { AuthService } from '../../../../services/auth.service';
import { clickDialogButton, hasOpenDialog, openDialog } from '../../../../testing/dialogs';
import { currentUser } from '../../../../testing/fixtures';
import { UserSummary } from '../../models/user.model';
import { UsersPageComponent } from './users-page.component';

describe('UsersPageComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<UsersPageComponent>;
  let element: HTMLElement;

  function user(overrides: Partial<UserSummary> = {}): UserSummary {
    return {
      id: 'u2',
      userName: 'bob',
      displayName: null,
      isAdmin: false,
      createdAt: '2026-12-01T00:00:00Z',
      lastSignInAt: null,
      ...overrides,
    };
  }

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [UsersPageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);

    // Signed in as u1 (ada, admin).
    const session = TestBed.inject(AuthService).session();
    http.expectOne('/api/auth/session').flush({ user: currentUser(), setupRequired: false });
    await session;

    fixture = TestBed.createComponent(UsersPageComponent);
    element = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    TestBed.tick();
    http
      .expectOne('/api/admin/users')
      .flush([user({ id: 'u1', userName: 'ada', isAdmin: true }), user()]);
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  /** Lets the page's promise chain finish (it may start a reload, which stays pending). */
  async function settle(): Promise<void> {
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
  }

  function rows(): HTMLTableRowElement[] {
    return [...element.querySelectorAll<HTMLTableRowElement>('tbody tr')];
  }

  function button(row: HTMLElement, text: string): HTMLButtonElement {
    return [...row.querySelectorAll('button')].find((b) => b.textContent?.includes(text))!;
  }

  it('lists users and offers no actions on your own account', () => {
    const [self, other] = rows();

    expect(self.textContent).toContain('(you)');
    expect(self.querySelectorAll('button').length).toBe(0);
    expect(other.textContent).toContain('Never');
    expect(button(other, 'Make admin')).toBeTruthy();
  });

  it('adds a user in a dialog', async () => {
    [...element.querySelectorAll('button')]
      .find((b) => b.textContent?.includes('Add user'))!
      .click();
    const dialog = await openDialog();
    const field = (name: string) =>
      dialog.querySelector<HTMLInputElement>(`input[formControlName="${name}"]`)!;
    field('userName').value = 'carol';
    field('userName').dispatchEvent(new Event('input'));
    field('password').value = 'a long password';
    field('password').dispatchEvent(new Event('input'));
    dialog.querySelector('form')!.dispatchEvent(new Event('submit'));

    const request = http.expectOne((r) => r.url === '/api/admin/users' && r.method === 'POST');
    expect(request.request.body).toEqual({
      userName: 'carol',
      displayName: null,
      password: 'a long password',
      isAdmin: false,
    });
    request.flush(user({ id: 'u3', userName: 'carol' }));
    await settle();
    http.expectOne('/api/admin/users').flush([user(), user({ id: 'u3', userName: 'carol' })]);
    await fixture.whenStable();

    expect(await hasOpenDialog()).toBe(false);
    expect(element.querySelector('[role="status"]')?.textContent).toContain('Added carol');
  });

  it('cancels adding a user', async () => {
    [...element.querySelectorAll('button')]
      .find((b) => b.textContent?.includes('Add user'))!
      .click();
    await clickDialogButton('Cancel');
    expect(await hasOpenDialog()).toBe(false);
    expect(element.querySelector('[role="status"]')).toBeNull();
  });

  it('promotes a user and reloads the list', async () => {
    button(rows()[1], 'Make admin').click();
    const request = http.expectOne('/api/admin/users/u2');
    expect(request.request.method).toBe('PATCH');
    expect(request.request.body).toEqual({ isAdmin: true });
    request.flush(user({ isAdmin: true }));
    await settle();

    http.expectOne('/api/admin/users').flush([user({ isAdmin: true })]);
    await fixture.whenStable();
    expect(element.querySelector('[role="status"]')?.textContent).toContain('now an admin');
  });

  it('resets a password in a dialog', async () => {
    button(rows()[1], 'Reset password').click();
    const dialog = await openDialog();
    expect(dialog.textContent).toContain('Reset the password of bob');
    const input = dialog.querySelector<HTMLInputElement>('input[type="password"]')!;

    // Too short: the dialog says so and sends nothing.
    input.value = 'short';
    input.dispatchEvent(new Event('input'));
    dialog.querySelector('form')!.dispatchEvent(new Event('submit'));
    await settle();
    expect(dialog.querySelector('.field-error')).toBeTruthy();
    http.expectNone('/api/admin/users/u2/password');

    input.value = 'a new password';
    input.dispatchEvent(new Event('input'));
    dialog.querySelector('form')!.dispatchEvent(new Event('submit'));
    const request = http.expectOne('/api/admin/users/u2/password');
    expect(request.request.body).toEqual({ password: 'a new password' });
    request.flush(null, { status: 204, statusText: 'No Content' });
    await settle();
    await fixture.whenStable();

    expect(await hasOpenDialog()).toBe(false);
    expect(element.querySelector('[role="status"]')?.textContent).toContain('Password of bob');
  });

  it('keeps the reset dialog open with the API error', async () => {
    button(rows()[1], 'Reset password').click();
    const dialog = await openDialog();
    const input = dialog.querySelector<HTMLInputElement>('input[type="password"]')!;
    input.value = 'a new password';
    input.dispatchEvent(new Event('input'));
    dialog.querySelector('form')!.dispatchEvent(new Event('submit'));
    http
      .expectOne('/api/admin/users/u2/password')
      .flush({ detail: 'Nope.' }, { status: 400, statusText: 'Bad Request' });
    await settle();

    expect(dialog.querySelector('[role="alert"]')?.textContent).toContain('Nope.');
    await clickDialogButton('Cancel');
    expect(await hasOpenDialog()).toBe(false);
    expect(element.querySelector('[role="status"]')).toBeNull();
  });

  it('deletes only after confirmation and shows API errors', async () => {
    button(rows()[1], 'Delete').click();
    await clickDialogButton('Cancel');
    http.expectNone('/api/admin/users/u2');

    button(rows()[1], 'Delete').click();
    await clickDialogButton('Delete user');
    http
      .expectOne('/api/admin/users/u2')
      .flush(
        { detail: 'The last admin cannot be deleted.' },
        { status: 409, statusText: 'Conflict' },
      );
    await settle();
    await fixture.whenStable();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('last admin');
  });

  describe('toolbar', () => {
    it('is left out for a short list', () => {
      expect(element.querySelector('app-list-toolbar')).toBeNull();
    });

    it('searches by name and filters by role', () => {
      fixture.componentRef.setInput('q', 'BOB');
      fixture.detectChanges();
      expect(rows().map((r) => r.textContent)).toEqual([expect.stringContaining('bob')]);
      expect(element.textContent).toContain('1 of 2 users');

      fixture.componentRef.setInput('q', '');
      fixture.componentRef.setInput('role', 'admin');
      fixture.detectChanges();
      expect(rows()).toHaveLength(1);
      expect(rows()[0].textContent).toContain('ada');

      fixture.componentRef.setInput('q', 'nobody');
      fixture.detectChanges();
      expect(element.textContent).toContain('No users match these filters.');
    });

    it('puts the search, role and clear action in the query string', () => {
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
      fixture.componentRef.setInput('role', 'user');
      fixture.detectChanges();

      const select = element.querySelector<HTMLSelectElement>('select')!;
      select.value = 'admin';
      select.dispatchEvent(new Event('change'));
      expect(navigate).toHaveBeenCalledWith([], {
        queryParams: { role: 'admin' },
        queryParamsHandling: 'merge',
      });

      [...element.querySelectorAll('button')]
        .find((b) => b.textContent?.includes('Clear all'))!
        .click();
      expect(navigate).toHaveBeenCalledWith([], {
        queryParams: { q: null, role: null },
        queryParamsHandling: 'merge',
      });
    });
  });
});
