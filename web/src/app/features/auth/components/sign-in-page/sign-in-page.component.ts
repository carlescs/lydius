import { HttpErrorResponse } from '@angular/common/http';
import {
  afterRenderEffect,
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { IconComponent } from '../../../../components/icon/icon.component';
import { apiErrorMessage } from '../../../../services/api.service';
import { AuthService } from '../../../../services/auth.service';
import { passkeyErrorMessage, WebAuthnService } from '../../../../services/webauthn.service';
import { oidcErrorMessage, OidcProviderButton } from '../../models/external-login.model';
import { ExternalLoginsService } from '../../services/external-logins.service';
import { PasskeysService } from '../../services/passkeys.service';

/** Renews the autofill request a minute before the server's challenge (`Passkeys.CeremonyLifetime`) expires. */
const AUTOFILL_RENEWAL_MS = 4 * 60 * 1000;

/**
 * Sign-in with a passkey (button or the user name field's autofill; ADR 0017), an OpenID Connect
 * provider (ADR 0053) or a password.
 */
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
  private readonly externalLogins = inject(ExternalLoginsService);

  /** Where to go after signing in (`?returnUrl=`); only paths inside the app are followed. */
  readonly returnUrl = input<string>();
  /** Why a sign-in with a provider failed (`?oidcError=`, set by the API's callback). */
  readonly oidcError = input<string>();

  protected readonly providers = this.externalLogins.providers();

  private readonly passkeyStatus = inject(PasskeysService).status();
  /** Whether the server offers passkeys (ADR 0054); false until it says so. */
  protected readonly passkeysEnabled = computed(() => this.passkeyStatus.value()?.enabled === true);
  /** Whether to show the passkey button: the server offers passkeys and this browser can use them. */
  protected readonly offerPasskeys = computed(
    () => this.passkeysEnabled() && this.webAuthn.supported(),
  );
  /** Which sign-in is running, if any. */
  protected readonly busy = signal<'password' | 'passkey' | 'provider' | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly providerError = computed(() => oidcErrorMessage(this.oidcError()));
  protected readonly form = inject(NonNullableFormBuilder).group({
    userName: ['', Validators.required],
    password: ['', Validators.required],
  });

  /** The pending autofill request; aborted when the user signs in another way or leaves. */
  private autofill?: AbortController;
  private autofillStartedAt = 0;
  private renewTimer?: ReturnType<typeof setTimeout>;
  private destroyed = false;

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      this.destroyed = true;
      this.stopAutofill();
      document.removeEventListener('visibilitychange', this.renewIfStale);
    });
    document.addEventListener('visibilitychange', this.renewIfStale);
    // Once the server says passkeys are on (and the user name field is rendered).
    afterRenderEffect(() => {
      if (this.passkeysEnabled()) {
        untracked(() => void this.offerPasskeysInAutofill());
      }
    });
  }

  protected async signIn(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.stopAutofill();
    const { userName, password } = this.form.getRawValue();
    this.busy.set('password');
    this.error.set(null);
    try {
      await this.auth.signIn(userName.trim(), password);
      await this.router.navigateByUrl(this.safeReturnUrl());
    } catch (error) {
      this.form.controls.password.reset();
      this.error.set(apiErrorMessage(error, 'Could not sign in. Is the API running?'));
      void this.offerPasskeysInAutofill();
    } finally {
      this.busy.set(null);
    }
  }

  /** Leaves for the provider's sign-in page; the API's callback brings the browser back. */
  protected async signInWithProvider(provider: OidcProviderButton): Promise<void> {
    this.stopAutofill();
    this.busy.set('provider');
    this.error.set(null);
    try {
      await this.externalLogins.signIn(provider.id, this.safeReturnUrl());
    } catch (error) {
      this.error.set(apiErrorMessage(error, `Could not sign in with ${provider.name}.`));
      this.busy.set(null);
      void this.offerPasskeysInAutofill();
    }
  }

  protected async signInWithPasskey(): Promise<void> {
    this.stopAutofill();
    this.busy.set('passkey');
    this.error.set(null);
    try {
      if (await this.auth.signInWithPasskey()) {
        await this.router.navigateByUrl(this.safeReturnUrl());
        return;
      }
    } catch (error) {
      this.error.set(passkeyErrorMessage(error, 'Could not sign in with the passkey.'));
    } finally {
      this.busy.set(null);
    }
    void this.offerPasskeysInAutofill(); // cancelled or refused: the suggestions may still be used
  }

  /**
   * Lets the browser list this site's passkeys in the user name field's suggestions. The server's
   * challenge expires after five minutes (and some browsers end the request then), so the request
   * is renewed before that: a passkey picked from a page left open still signs in.
   */
  private async offerPasskeysInAutofill(): Promise<void> {
    this.stopAutofill();
    if (
      !this.passkeysEnabled() ||
      !(await this.webAuthn.autofillSupported()) ||
      this.destroyed ||
      this.busy() !== null
    ) {
      return;
    }
    this.stopAutofill(); // another call may have started one while this one waited
    const autofill = new AbortController();
    this.autofill = autofill;
    this.autofillStartedAt = Date.now();
    this.renewTimer = setTimeout(() => this.renewAutofill(), AUTOFILL_RENEWAL_MS);
    try {
      if (await this.auth.signInWithPasskey({ autofill: true, signal: autofill.signal })) {
        await this.router.navigateByUrl(this.safeReturnUrl());
        return;
      }
    } catch (error) {
      // The user never asked for this request: only a passkey they picked is worth an error.
      if (error instanceof HttpErrorResponse && (error.status === 400 || error.status === 401)) {
        this.error.set(passkeyErrorMessage(error, 'Could not sign in with the passkey.'));
        if (this.autofill === autofill) {
          void this.offerPasskeysInAutofill(); // a fresh challenge, so picking again works
        }
      }
    } finally {
      if (this.autofill === autofill) {
        clearTimeout(this.renewTimer);
      }
    }
  }

  /** Replaces the autofill request with one carrying a fresh challenge. */
  private renewAutofill(): void {
    if (this.autofill && !this.autofill.signal.aborted && this.busy() === null) {
      void this.offerPasskeysInAutofill();
    }
  }

  /** Timers stop while a computer sleeps: back on the page, renew a challenge that may have expired. */
  private readonly renewIfStale = (): void => {
    if (
      document.visibilityState === 'visible' &&
      Date.now() - this.autofillStartedAt >= AUTOFILL_RENEWAL_MS
    ) {
      this.renewAutofill();
    }
  };

  private stopAutofill(): void {
    clearTimeout(this.renewTimer);
    this.autofill?.abort();
    this.autofill = undefined;
  }

  private safeReturnUrl(): string {
    const url = this.returnUrl();
    return url && url.startsWith('/') && !url.startsWith('//') ? url : '/';
  }
}
