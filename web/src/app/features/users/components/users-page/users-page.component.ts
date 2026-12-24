import { Dialog } from '@angular/cdk/dialog';
import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { IconComponent } from '../../../../components/icon/icon.component';
import { ListToolbarComponent } from '../../../../components/list-toolbar/list-toolbar.component';
import { ActiveFilter } from '../../../../components/list-toolbar/list-toolbar.model';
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
import { WhenPipe } from '../../../../pipes/when.pipe';
import { PageHeaderComponent } from '../../../../components/page-header/page-header.component';

/**
 * Admins list, add and remove users, change their role and reset their password. `?q=…&role=admin` searches
 * by name and filters by role (ADR 0058); the toolbar shows from six users on.
 */
@Component({
  selector: 'app-users-page',
  imports: [
    PageHeaderComponent,
    RouterLink,
    WhenPipe,
    SkeletonComponent,
    LoadErrorComponent,
    DatePipe,
    IconComponent,
    ListToolbarComponent,
  ],
  templateUrl: './users-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UsersPageComponent {
  private readonly toasts = inject(ToastService);
  private readonly service = inject(UsersService);
  private readonly dialogs = inject(DialogService);
  private readonly dialog = inject(Dialog);
  private readonly router = inject(Router);

  /** Query parameters. */
  readonly q = input<string, unknown>('', {
    transform: (v) => (typeof v === 'string' ? v : ''),
  });
  readonly role = input(undefined, {
    transform: (v: unknown): 'admin' | 'user' | undefined =>
      v === 'admin' || v === 'user' ? v : undefined,
  });

  protected readonly users = this.service.users();
  protected readonly currentUser = inject(AuthService).user;
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly shown = computed(() => {
    const search = this.q().trim().toLowerCase();
    const role = this.role();
    return this.users
      .value()
      .filter(
        (u) =>
          (!role || u.isAdmin === (role === 'admin')) &&
          (!search || `${u.userName} ${u.displayName ?? ''}`.toLowerCase().includes(search)),
      );
  });

  protected readonly showToolbar = computed(
    () => this.users.value().length > 5 || !!this.q() || !!this.role(),
  );

  protected readonly activeFilters = computed<readonly ActiveFilter[]>(() => [
    ...(this.q() ? [{ key: 'q', label: `“${this.q()}”` }] : []),
    ...(this.role() ? [{ key: 'role', label: this.role() === 'admin' ? 'Admins' : 'Users' }] : []),
  ]);

  protected readonly summary = computed(() => {
    const total = this.users.value().length;
    const count = this.shown().length;
    const noun = total === 1 ? 'user' : 'users';
    return this.activeFilters().length > 0 ? `${count} of ${total} ${noun}` : `${total} ${noun}`;
  });

  protected setParam(name: 'q' | 'role', value: string): void {
    void this.router.navigate([], {
      queryParams: { [name]: value || null },
      queryParamsHandling: 'merge',
    });
  }

  protected clearFilters(): void {
    void this.router.navigate([], {
      queryParams: { q: null, role: null },
      queryParamsHandling: 'merge',
    });
  }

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
