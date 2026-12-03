import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthService } from '../../../../services/auth.service';
import { currentUser } from '../../../../testing/fixtures';
import { SignInPageComponent } from './sign-in-page.component';

@Component({ template: '' })
class BlankComponent {}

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
    fixture = TestBed.createComponent(SignInPageComponent);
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
});
