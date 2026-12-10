import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { IconComponent } from '../../../../components/icon/icon.component';
import { NotificationPreferences } from '../../../../models/session.model';
import { apiErrorMessage } from '../../../../services/api.service';
import { AuthService } from '../../../../services/auth.service';
import { DialogService } from '../../../../services/dialog.service';
import { PushDevice } from '../../models/push-device.model';
import { PushNotificationsService } from '../../services/push-notifications.service';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { ToastService } from '../../../../services/toast.service';
import { WhenPipe } from '../../../../pipes/when.pipe';

/**
 * Push notifications on the account page (ADR 0028): turn them on for this device, pick the events,
 * see and remove the user's other devices, send a test.
 */
@Component({
  selector: 'app-notifications-card',
  imports: [WhenPipe, LoadErrorComponent, DatePipe, IconComponent],
  templateUrl: './notifications-card.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotificationsCardComponent {
  private readonly toasts = inject(ToastService);
  private readonly service = inject(PushNotificationsService);
  private readonly auth = inject(AuthService);
  private readonly dialogs = inject(DialogService);

  protected readonly unavailableReason = signal(this.service.unavailableReason());
  protected readonly devices = this.service.devices();
  protected readonly thisDevice = computed(
    () => this.devices.value().find((d) => this.service.isThisBrowser(d)) ?? null,
  );
  protected readonly preferences = computed(
    () =>
      this.auth.user()?.notifications ?? { mainGateFailed: true, mergeRequestGateFailed: false },
  );
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected isThisBrowser(device: PushDevice): boolean {
    return this.service.isThisBrowser(device);
  }

  protected async enable(): Promise<void> {
    this.start();
    try {
      const device = await this.service.enable();
      if (device) {
        this.toasts.show(`Notifications are on for ${device.name}.`);
        this.devices.reload();
      } else {
        this.unavailableReason.set(this.service.unavailableReason());
        this.error.set('Notifications were not allowed.');
      }
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'Could not turn on notifications.'));
    } finally {
      this.busy.set(false);
    }
  }

  protected async remove(device: PushDevice): Promise<void> {
    if (!this.isThisBrowser(device)) {
      const confirmed = await this.dialogs.confirm({
        title: 'Stop notifications',
        message: `“${device.name}” will no longer get notifications. Turn them on again from that device.`,
        confirmLabel: 'Stop notifications',
        danger: true,
      });
      if (!confirmed) {
        return;
      }
    }
    this.start();
    try {
      await this.service.remove(device);
      this.toasts.show(`Notifications are off for ${device.name}.`);
      this.devices.reload();
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'Could not turn off notifications.'));
    } finally {
      this.busy.set(false);
    }
  }

  protected async test(): Promise<void> {
    this.start();
    try {
      const result = await this.service.test();
      this.toasts.show(
        result.delivered === result.devices
          ? `Test notification sent to ${result.devices === 1 ? 'your device' : `all ${result.devices} devices`}.`
          : `Test notification sent to ${result.delivered} of ${result.devices} devices. Devices that no longer accept notifications were removed.`,
      );
      this.devices.reload();
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'Could not send the test notification.'));
    } finally {
      this.busy.set(false);
    }
  }

  protected async toggle(
    event: keyof NotificationPreferences,
    input: HTMLInputElement,
  ): Promise<void> {
    this.error.set(null);
    try {
      await this.auth.setNotifications({ [event]: input.checked });
    } catch (error) {
      input.checked = !input.checked;
      this.error.set(apiErrorMessage(error, 'Could not save your notification settings.'));
    }
  }

  private start(): void {
    this.busy.set(true);
    this.error.set(null);
  }
}
