import { DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MIN_PASSWORD_LENGTH, USER_NAME_PATTERN } from '../../../../models/session.model';
import { apiErrorMessage } from '../../../../services/api.service';
import { UserSummary } from '../../models/user.model';
import { UsersService } from '../../services/users.service';

/** Adds a user with an initial password, which the admin passes on to them. Closes with the user. */
@Component({
  selector: 'app-new-user-dialog',
  imports: [ReactiveFormsModule],
  templateUrl: './new-user-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'dialog-panel' },
})
export class NewUserDialogComponent {
  private readonly users = inject(UsersService);

  protected readonly ref = inject<DialogRef<UserSummary>>(DialogRef);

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
      this.ref.close(user);
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'Could not create the user.'));
    } finally {
      this.submitting.set(false);
    }
  }
}
