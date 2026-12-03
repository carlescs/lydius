import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AuthService } from '../../../../services/auth.service';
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

  it('resets a password inline', async () => {
    button(rows()[1], 'Reset password').click();
    await fixture.whenStable();
    await settle();
    const input = rows()[1].querySelector<HTMLInputElement>('input[type="password"]')!;
    input.value = 'a new password';
    input.dispatchEvent(new Event('input'));
    rows()[1].querySelector('form')!.dispatchEvent(new Event('submit'));

    const request = http.expectOne('/api/admin/users/u2/password');
    expect(request.request.body).toEqual({ password: 'a new password' });
    request.flush(null, { status: 204, statusText: 'No Content' });
    await settle();
    http.expectOne('/api/admin/users').flush([user()]);
    await fixture.whenStable();

    expect(element.querySelector('[role="status"]')?.textContent).toContain('Password of bob');
    expect(rows()[0].querySelector('input[type="password"]')).toBeNull();
  });

  it('deletes only after confirmation and shows API errors', async () => {
    const confirm = vi
      .spyOn(window, 'confirm')
      .mockReturnValueOnce(false)
      .mockReturnValueOnce(true);

    button(rows()[1], 'Delete').click();
    http.expectNone('/api/admin/users/u2');

    button(rows()[1], 'Delete').click();
    http
      .expectOne('/api/admin/users/u2')
      .flush(
        { detail: 'The last admin cannot be deleted.' },
        { status: 409, statusText: 'Conflict' },
      );
    await settle();
    await fixture.whenStable();

    expect(confirm).toHaveBeenCalledTimes(2);
    expect(element.querySelector('[role="alert"]')?.textContent).toContain('last admin');
    confirm.mockRestore();
  });
});
