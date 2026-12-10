import { Dialog } from '@angular/cdk/dialog';
import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { IconComponent } from '../../../../components/icon/icon.component';
import { apiErrorMessage } from '../../../../services/api.service';
import { AuthService } from '../../../../services/auth.service';
import { DialogService } from '../../../../services/dialog.service';
import { UserSummary } from '../../models/user.model';
import { UsersService } from '../../services/users.service';
import { NewUserDialogComponent } from '../new-user-dialog/new-user-dialog.component';
import { ResetPasswordDialogComponent } from '../reset-password-dialog/reset-password-dialog.component';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { ToastService } from '../../../../services/toast.service';

/** Admins list, add and remove users, change their role and reset their password. */
@Component({
  selector: 'app-users-page',
  imports: [SkeletonComponent, LoadErrorComponent, DatePipe, IconComponent],
  templateUrl: './users-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UsersPageComponent {
  private readonly toasts = inject(ToastService);
  private readonly service = inject(UsersService);
  private readonly dialogs = inject(DialogService);
  private readonly dialog = inject(Dialog);

  protected readonly users = this.service.users();
  protected readonly currentUser = inject(AuthService).user;
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected isSelf(user: UserSummary): boolean {
    return this.currentUser()?.id === user.id;
  }

  protected async add(): Promise<void> {
    const ref = this.dialog.open<UserSummary>(NewUserDialogComponent, {
      ariaLabelledBy: 'new-user-title',
    });
    const user = await firstValueFrom(ref.closed);
    if (user) {
      this.show(`Added ${user.userName}. Give them their initial password.`);
      this.users.reload();
    }
  }

  protected toggleAdmin(user: UserSummary): Promise<void> {
    return this.run(
      () => this.service.setAdmin(user.id, !user.isAdmin),
      `${user.userName} is ${user.isAdmin ? 'no longer an admin' : 'now an admin'}.`,
    );
  }

  protected async resetPassword(user: UserSummary): Promise<void> {
    const ref = this.dialog.open<boolean, UserSummary>(ResetPasswordDialogComponent, {
      data: user,
      ariaLabelledBy: 'reset-password-title',
    });
    if (await firstValueFrom(ref.closed)) {
      this.show(`Password of ${user.userName} reset. Their sessions were signed out.`);
    }
  }

  protected async delete(user: UserSummary): Promise<void> {
    const confirmed = await this.dialogs.confirm({
      title: `Delete ${user.userName}?`,
      message: 'They are signed out and cannot sign in again.',
      confirmLabel: 'Delete user',
      danger: true,
    });
    if (!confirmed) {
      return;
    }
    await this.run(() => this.service.delete(user.id), `Deleted ${user.userName}.`);
  }

  private async run(action: () => Promise<unknown>, success: string): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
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
    this.toasts.show(message);
  }
}
