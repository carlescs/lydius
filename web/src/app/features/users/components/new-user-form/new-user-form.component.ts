import { ChangeDetectionStrategy, Component, inject, output, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MIN_PASSWORD_LENGTH, USER_NAME_PATTERN } from '../../../../models/session.model';
import { apiErrorMessage } from '../../../../services/api.service';
import { UserSummary } from '../../models/user.model';
import { UsersService } from '../../services/users.service';

/** Adds a user with an initial password, which the admin passes on to them. */
@Component({
  selector: 'app-new-user-form',
  imports: [ReactiveFormsModule],
  templateUrl: './new-user-form.component.html',
  styleUrl: './new-user-form.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NewUserFormComponent {
  private readonly users = inject(UsersService);

  readonly created = output<UserSummary>();

  protected readonly minPasswordLength = MIN_PASSWORD_LENGTH;
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    userName: ['', [Validators.required, Validators.pattern(USER_NAME_PATTERN)]],
    displayName: [''],
    password: ['', [Validators.required, Validators.minLength(MIN_PASSWORD_LENGTH)]],
    isAdmin: [false],
  });

  protected async create(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { userName, displayName, password, isAdmin } = this.form.getRawValue();
    this.submitting.set(true);
    this.error.set(null);
    try {
      const user = await this.users.create({
        userName: userName.trim(),
        displayName: displayName.trim() || null,
        password,
        isAdmin,
      });
      this.form.reset();
      this.created.emit(user);
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'Could not create the user.'));
    } finally {
      this.submitting.set(false);
    }
  }
}
