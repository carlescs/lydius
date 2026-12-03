import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MIN_PASSWORD_LENGTH } from '../../../../models/session.model';
import { apiErrorMessage } from '../../../../services/api.service';
import { AuthService } from '../../../../services/auth.service';
import { UserSummary } from '../../models/user.model';
import { UsersService } from '../../services/users.service';
import { NewUserFormComponent } from '../new-user-form/new-user-form.component';

/** Admins list, add and remove users, change their role and reset their password. */
@Component({
  selector: 'app-users-page',
  imports: [DatePipe, FormsModule, NewUserFormComponent],
  templateUrl: './users-page.component.html',
  styleUrl: './users-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UsersPageComponent {
  private readonly service = inject(UsersService);

  protected readonly users = this.service.users();
  protected readonly currentUser = inject(AuthService).user;
  protected readonly minPasswordLength = MIN_PASSWORD_LENGTH;
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);
  /** The user whose password is being reset, and the new password typed so far. */
  protected readonly resetting = signal<string | null>(null);
  protected readonly newPassword = signal('');

  protected isSelf(user: UserSummary): boolean {
    return this.currentUser()?.id === user.id;
  }

  protected onCreated(user: UserSummary): void {
    this.show(`Added ${user.userName}. Give them their initial password.`);
    this.users.reload();
  }

  protected toggleAdmin(user: UserSummary): Promise<void> {
    return this.run(
      () => this.service.setAdmin(user.id, !user.isAdmin),
      `${user.userName} is ${user.isAdmin ? 'no longer an admin' : 'now an admin'}.`,
    );
  }

  protected startReset(user: UserSummary): void {
    this.resetting.set(user.id);
    this.newPassword.set('');
  }

  protected cancelReset(): void {
    this.resetting.set(null);
  }

  protected async savePassword(user: UserSummary): Promise<void> {
    if (this.newPassword().length < MIN_PASSWORD_LENGTH) {
      this.error.set(`The password needs at least ${MIN_PASSWORD_LENGTH} characters.`);
      return;
    }
    await this.run(
      () => this.service.setPassword(user.id, this.newPassword()),
      `Password of ${user.userName} reset. Their sessions were signed out.`,
    );
    if (!this.error()) {
      this.resetting.set(null);
    }
  }

  protected delete(user: UserSummary): Promise<void> {
    if (!confirm(`Delete ${user.userName}? They will be signed out and cannot sign in again.`)) {
      return Promise.resolve();
    }
    return this.run(() => this.service.delete(user.id), `Deleted ${user.userName}.`);
  }

  private async run(action: () => Promise<unknown>, success: string): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    this.notice.set(null);
    try {
      await action();
      this.show(success);
      this.users.reload();
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'The change could not be saved.'));
    } finally {
      this.busy.set(false);
    }
  }

  private show(message: string): void {
    this.error.set(null);
    this.notice.set(message);
  }
}
