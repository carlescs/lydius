import { HttpErrorResponse } from '@angular/common/http';
import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  input,
  signal,
} from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { IconComponent } from '../../../../components/icon/icon.component';
import { apiErrorMessage } from '../../../../services/api.service';
import { AuthService } from '../../../../services/auth.service';
import { passkeyErrorMessage, WebAuthnService } from '../../../../services/webauthn.service';

/** Sign-in with a passkey (button or the user name field's autofill) or a password (ADR 0017). */
@Component({
  selector: 'app-sign-in-page',
  imports: [ReactiveFormsModule, IconComponent],
  templateUrl: './sign-in-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SignInPageComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly webAuthn = inject(WebAuthnService);

  /** Where to go after signing in (`?returnUrl=`); only paths inside the app are followed. */
  readonly returnUrl = input<string>();

  protected readonly passkeysSupported = this.webAuthn.supported();
  /** Which sign-in is running, if any. */
  protected readonly busy = signal<'password' | 'passkey' | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    userName: ['', Validators.required],
    password: ['', Validators.required],
  });

  /** The pending autofill request; aborted when the user signs in another way or leaves. */
  private autofill?: AbortController;

  constructor() {
    inject(DestroyRef).onDestroy(() => this.autofill?.abort());
    afterNextRender(() => void this.offerPasskeysInAutofill());
  }

  protected async signIn(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.autofill?.abort();
    const { userName, password } = this.form.getRawValue();
    this.busy.set('password');
    this.error.set(null);
    try {
      await this.auth.signIn(userName.trim(), password);
      await this.router.navigateByUrl(this.safeReturnUrl());
    } catch (error) {
      this.form.controls.password.reset();
      this.error.set(apiErrorMessage(error, 'Could not sign in. Is the API running?'));
    } finally {
      this.busy.set(null);
    }
  }

  protected async signInWithPasskey(): Promise<void> {
    this.autofill?.abort();
    this.busy.set('passkey');
    this.error.set(null);
    try {
      if (await this.auth.signInWithPasskey()) {
        await this.router.navigateByUrl(this.safeReturnUrl());
      }
    } catch (error) {
      this.error.set(passkeyErrorMessage(error, 'Could not sign in with the passkey.'));
    } finally {
      this.busy.set(null);
    }
  }

  /** Lets the browser list this site's passkeys in the user name field's suggestions. */
  private async offerPasskeysInAutofill(): Promise<void> {
    if (!(await this.webAuthn.autofillSupported())) {
      return;
    }
    this.autofill = new AbortController();
    try {
      if (await this.auth.signInWithPasskey({ autofill: true, signal: this.autofill.signal })) {
        await this.router.navigateByUrl(this.safeReturnUrl());
      }
    } catch (error) {
      // The user never asked for this request: only a refused passkey they picked is worth showing.
      if (error instanceof HttpErrorResponse && error.status === 401) {
        this.error.set(passkeyErrorMessage(error, 'Could not sign in with the passkey.'));
      }
    }
  }

  private safeReturnUrl(): string {
    const url = this.returnUrl();
    return url && url.startsWith('/') && !url.startsWith('//') ? url : '/';
  }
}
