import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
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
import { NotificationsCardComponent } from '../notifications-card/notifications-card.component';
import { PasskeysCardComponent } from '../passkeys-card/passkeys-card.component';

function passwordsMatch(group: AbstractControl): ValidationErrors | null {
  const { newPassword, confirmPassword } = group.value as Record<string, string>;
  return newPassword === confirmPassword ? null : { mismatch: true };
}

/** The signed-in user's profile, their theme, notifications, a form to change their password, their passkeys and, with MCP on, their access tokens. */
@Component({
  selector: 'app-account-page',
  imports: [
    ReactiveFormsModule,
    AppearanceCardComponent,
    NotificationsCardComponent,
    PasskeysCardComponent,
    AccessTokensCardComponent,
  ],
  templateUrl: './account-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountPageComponent {
  private readonly auth = inject(AuthService);

  protected readonly user = this.auth.user;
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
      currentPassword: ['', Validators.required],
      newPassword: ['', [Validators.required, Validators.minLength(MIN_PASSWORD_LENGTH)]],
      confirmPassword: ['', Validators.required],
    },
    { validators: passwordsMatch },
  );

  protected async changePassword(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { currentPassword, newPassword } = this.form.getRawValue();
    this.submitting.set(true);
    this.error.set(null);
    this.saved.set(false);
    try {
      await this.auth.changePassword(currentPassword, newPassword);
      this.form.reset();
      this.saved.set(true);
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'Could not change the password.'));
    } finally {
      this.submitting.set(false);
    }
  }
}
