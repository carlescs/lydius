import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MIN_PASSWORD_LENGTH } from '../../../../models/session.model';
import { apiErrorMessage } from '../../../../services/api.service';
import { UserSummary } from '../../models/user.model';
import { UsersService } from '../../services/users.service';

/** Sets a new password for a user. Closes with `true` once saved; errors stay in the dialog. */
@Component({
  selector: 'app-reset-password-dialog',
  imports: [ReactiveFormsModule],
  templateUrl: './reset-password-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'dialog-panel' },
})
export class ResetPasswordDialogComponent {
  private readonly users = inject(UsersService);
  protected readonly ref = inject<DialogRef<boolean>>(DialogRef);
  protected readonly user = inject<UserSummary>(DIALOG_DATA);

  protected readonly minPasswordLength = MIN_PASSWORD_LENGTH;
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    password: ['', [Validators.required, Validators.minLength(MIN_PASSWORD_LENGTH)]],
  });

  protected async save(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.submitting.set(true);
    this.error.set(null);
    try {
      await this.users.setPassword(this.user.id, this.form.getRawValue().password);
      this.ref.close(true);
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'The password could not be reset.'));
    } finally {
      this.submitting.set(false);
    }
  }
}
