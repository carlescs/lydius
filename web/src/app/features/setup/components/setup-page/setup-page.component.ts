import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MIN_PASSWORD_LENGTH, USER_NAME_PATTERN } from '../../../../models/session.model';
import { apiErrorMessage } from '../../../../services/api.service';
import { AuthService } from '../../../../services/auth.service';

type Step = 'welcome' | 'admin' | 'done';

function passwordsMatch(group: AbstractControl): ValidationErrors | null {
  const { password, confirmPassword } = group.value as Record<string, string>;
  return password === confirmPassword ? null : { mismatch: true };
}

/**
 * The initial configuration assistant, shown while the server has no users: a welcome, the first
 * admin account (with the setup token from the API's log), then what to do next. The admin is
 * signed in when the account is created.
 */
@Component({
  selector: 'app-setup-page',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './setup-page.component.html',
  styleUrl: './setup-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SetupPageComponent {
  private readonly auth = inject(AuthService);

  protected readonly steps: readonly { readonly id: Step; readonly label: string }[] = [
    { id: 'welcome', label: 'Welcome' },
    { id: 'admin', label: 'Admin account' },
    { id: 'done', label: 'Done' },
  ];
  protected readonly step = signal<Step>('welcome');
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly user = this.auth.user;
  protected readonly minPasswordLength = MIN_PASSWORD_LENGTH;

  protected readonly form = inject(NonNullableFormBuilder).group(
    {
      setupToken: ['', Validators.required],
      userName: ['admin', [Validators.required, Validators.pattern(USER_NAME_PATTERN)]],
      displayName: [''],
      password: ['', [Validators.required, Validators.minLength(MIN_PASSWORD_LENGTH)]],
      confirmPassword: ['', Validators.required],
    },
    { validators: passwordsMatch },
  );

  protected isCurrent(step: Step): boolean {
    return this.step() === step;
  }

  protected isPast(step: Step): boolean {
    const order = this.steps.map((s) => s.id);
    return order.indexOf(step) < order.indexOf(this.step());
  }

  protected start(): void {
    this.step.set('admin');
  }

  protected back(): void {
    this.step.set('welcome');
  }

  protected async createAdmin(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { setupToken, userName, displayName, password } = this.form.getRawValue();
    this.submitting.set(true);
    this.error.set(null);
    try {
      await this.auth.createFirstAdmin({
        setupToken: setupToken.trim(),
        userName: userName.trim(),
        displayName: displayName.trim() || null,
        password,
      });
      this.step.set('done');
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'Could not create the admin account. Try again.'));
    } finally {
      this.submitting.set(false);
    }
  }
}
