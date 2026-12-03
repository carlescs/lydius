import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { currentUser } from '../../../../testing/fixtures';
import { SetupPageComponent } from './setup-page.component';

describe('SetupPageComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<SetupPageComponent>;
  let element: HTMLElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [SetupPageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(SetupPageComponent);
    element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  function type(name: string, value: string): void {
    const input = element.querySelector<HTMLInputElement>(`input[formcontrolname="${name}"]`)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  async function click(text: string): Promise<void> {
    const button = [...element.querySelectorAll('button')].find((b) =>
      b.textContent?.includes(text),
    )!;
    button.click();
    await fixture.whenStable();
  }

  /** Lets the component's promise chain finish, then renders. */
  async function settle(): Promise<void> {
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();
  }

  async function submit(): Promise<void> {
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  }

  it('walks from the welcome step to the admin account form', async () => {
    expect(element.querySelector('[aria-current="step"]')?.textContent).toContain('Welcome');

    await click('Get started');

    expect(element.querySelector('[aria-current="step"]')?.textContent).toContain('Admin account');
    expect(
      element.querySelector<HTMLInputElement>('input[formcontrolname="userName"]')?.value,
    ).toBe('admin');
  });

  it('checks the form before calling the API', async () => {
    await click('Get started');
    type('setupToken', '');
    type('userName', 'has space');
    type('password', 'short');
    type('confirmPassword', 'different');

    await submit();

    expect(element.textContent).toContain('no spaces');
    expect(element.textContent).toContain('At least 8 characters');
    expect(element.textContent).toContain('do not match');
    expect(element.textContent).toContain('Enter the setup token');
    http.expectNone('/api/setup/admin');
  });

  it('creates the first admin and shows the next steps', async () => {
    await click('Get started');
    type('setupToken', ' ABCD-EFGH-JKMN-PQRS-TUVW ');
    type('displayName', '  Ada Admin ');
    type('password', 'correct horse');
    type('confirmPassword', 'correct horse');

    await submit();
    const request = http.expectOne('/api/setup/admin');
    expect(request.request.body).toEqual({
      setupToken: 'ABCD-EFGH-JKMN-PQRS-TUVW',
      userName: 'admin',
      displayName: 'Ada Admin',
      password: 'correct horse',
    });
    request.flush(currentUser({ userName: 'admin', displayName: 'Ada Admin' }), {
      status: 201,
      statusText: 'Created',
    });
    await settle();

    expect(element.querySelector('[aria-current="step"]')?.textContent).toContain('Done');
    expect(element.textContent).toContain('signed in as Ada Admin');
    expect(element.querySelector('a[href="/settings/users"]')).toBeTruthy();
  });

  it('shows a wrong setup token', async () => {
    await click('Get started');
    type('setupToken', 'WRONG');
    type('password', 'correct horse');
    type('confirmPassword', 'correct horse');

    await submit();
    http
      .expectOne('/api/setup/admin')
      .flush(
        { errors: { setupToken: ["Wrong setup token. Copy it from the API's log."] } },
        { status: 403, statusText: 'Forbidden' },
      );
    await settle();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Wrong setup token');
  });

  it('shows the error when setup was already completed elsewhere', async () => {
    await click('Get started');
    type('setupToken', 'ABCD');
    type('password', 'correct horse');
    type('confirmPassword', 'correct horse');

    await submit();
    http
      .expectOne('/api/setup/admin')
      .flush(
        { detail: 'Setup is already complete. Sign in instead.' },
        { status: 409, statusText: 'Conflict' },
      );
    await settle();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('already complete');
  });
});
