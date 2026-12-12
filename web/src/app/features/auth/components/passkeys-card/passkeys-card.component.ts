import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { IconComponent } from '../../../../components/icon/icon.component';
import { passkeyErrorMessage } from '../../../../services/webauthn.service';
import { DialogService } from '../../../../services/dialog.service';
import { MAX_PASSKEY_NAME_LENGTH, Passkey } from '../../models/passkey.model';
import { PasskeysService } from '../../services/passkeys.service';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { ToastService } from '../../../../services/toast.service';
import { WhenPipe } from '../../../../pipes/when.pipe';

/**
 * The signed-in user's passkeys on the account page: list, add, remove (ADR 0017). While an admin
 * has turned passkeys off (ADR 0054), only removing is offered.
 */
@Component({
  selector: 'app-passkeys-card',
  imports: [
    WhenPipe,
    SkeletonComponent,
    LoadErrorComponent,
    DatePipe,
    ReactiveFormsModule,
    IconComponent,
  ],
  templateUrl: './passkeys-card.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PasskeysCardComponent {
  private readonly toasts = inject(ToastService);
  private readonly service = inject(PasskeysService);
  private readonly dialogs = inject(DialogService);

  protected readonly unavailableReason = this.service.unavailableReason();
  protected readonly passkeys = this.service.passkeys();
  private readonly status = this.service.status();
  /** True only once the server said passkeys are off, so the form does not flicker while loading. */
  protected readonly turnedOff = computed(() => this.status.value()?.enabled === false);
  protected readonly maxNameLength = MAX_PASSKEY_NAME_LENGTH;
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', Validators.maxLength(MAX_PASSKEY_NAME_LENGTH)],
  });

  protected async add(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.start();
    try {
      const added = await this.service.add(this.form.getRawValue().name.trim());
      if (added) {
        this.form.reset();
        this.toasts.show(`Passkey “${added.name}” added. Use it the next time you sign in.`);
        this.passkeys.reload();
      }
    } catch (error) {
      this.error.set(passkeyErrorMessage(error, 'Could not add the passkey.'));
    } finally {
      this.busy.set(false);
    }
  }

  protected async remove(passkey: Passkey): Promise<void> {
    const confirmed = await this.dialogs.confirm({
      title: 'Remove passkey',
      message: `You will no longer be able to sign in with “${passkey.name}”, and your other sessions will be signed out. Also delete it from your device or password manager.`,
      confirmLabel: 'Remove passkey',
      danger: true,
    });
    if (!confirmed) {
      return;
    }
    this.start();
    try {
      await this.service.remove(passkey.id);
      this.toasts.show(`Passkey “${passkey.name}” removed.`);
      this.passkeys.reload();
    } catch (error) {
      this.error.set(passkeyErrorMessage(error, 'Could not remove the passkey.'));
    } finally {
      this.busy.set(false);
    }
  }

  private start(): void {
    this.busy.set(true);
    this.error.set(null);
  }
}
