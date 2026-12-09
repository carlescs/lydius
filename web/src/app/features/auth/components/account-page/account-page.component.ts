import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { MIN_PASSWORD_LENGTH } from '../../../../models/session.model';
import { apiErrorMessage } from '../../../../services/api.service';
import { AuthService } from '../../../../services/auth.service';
import { AccessTokensCardComponent } from '../access-tokens-card/access-tokens-card.component';
import { AppearanceCardComponent } from '../appearance-card/appearance-card.component';
import { ConnectedAccountsCardComponent } from '../connected-accounts-card/connected-accounts-card.component';
import { NotificationsCardComponent } from '../notifications-card/notifications-card.component';
import { PasskeysCardComponent } from '../passkeys-card/passkeys-card.component';

function passwordsMatch(group: AbstractControl): ValidationErrors | null {
  const { newPassword, confirmPassword } = group.value as Record<string, string>;
  return newPassword === confirmPassword ? null : { mismatch: true };
}

/**
 * The signed-in user's profile, their theme, notifications, a form to change (or, for users created
 * by an OpenID Connect sign-in, set) their password, their passkeys, their connected provider
 * accounts and, with MCP on, their access tokens.
 */
@Component({
  selector: 'app-account-page',
  imports: [
    ReactiveFormsModule,
    AppearanceCardComponent,
    NotificationsCardComponent,
    PasskeysCardComponent,
    ConnectedAccountsCardComponent,
    AccessTokensCardComponent,
  ],
  templateUrl: './account-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountPageComponent {
  private readonly auth = inject(AuthService);

  /** Set by the API's callback after connecting a provider account (ADR 0051). */
  readonly oidcError = input<string>();
  readonly oidcConnected = input<string>();

  protected readonly user = this.auth.user;
  /** False for a user created by an OpenID Connect sign-in: they set a first password. */
  protected readonly hasPassword = computed(() => this.user()?.hasPassword ?? true);
  /** Up to two letters for the avatar: the display name's first words, else the user name's start. */
  protected readonly initials = computed(() => {
    const user = this.user();
    if (!user) return '';
    const words = (user.displayName ?? '').trim().split(/\s+/).filter(Boolean);
    const letters =
      words.length > 0 ? words.slice(0, 2).map((w) => [...w][0]) : [...user.userName].slice(0, 2);
    return letters.join('').toUpperCase();
  });
  protected readonly minPasswordLength = MIN_PASSWORD_LENGTH;
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly saved = signal(false);
  protected readonly form = inject(NonNullableFormBuilder).group(
    {
      // Required only when the user has a password (checked on submit).
      currentPassword: [''],
      newPassword: ['', [Validators.required, Validators.minLength(MIN_PASSWORD_LENGTH)]],
      confirmPassword: ['', Validators.required],
    },
    { validators: passwordsMatch },
  );

  protected async changePassword(): Promise<void> {
    const hasPassword = this.hasPassword();
    const { currentPassword, newPassword } = this.form.getRawValue();
    if (this.form.invalid || (hasPassword && !currentPassword)) {
      this.form.markAllAsTouched();
      return;
    }
    this.submitting.set(true);
    this.error.set(null);
    this.saved.set(false);
    try {
      await this.auth.changePassword(hasPassword ? currentPassword : null, newPassword);
      this.form.reset();
      this.saved.set(true);
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'Could not change the password.'));
    } finally {
      this.submitting.set(false);
    }
  }
}
