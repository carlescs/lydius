import { Dialog } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { IconComponent } from '../../../../components/icon/icon.component';
import { apiErrorMessage } from '../../../../services/api.service';
import { DialogService } from '../../../../services/dialog.service';
import { OidcProvider } from '../../models/oidc-provider.model';
import { OidcProvidersService } from '../../services/oidc-providers.service';
import { ServerSettingsService } from '../../services/server-settings.service';
import {
  OidcProviderDialogComponent,
  OidcProviderDialogData,
} from '../oidc-provider-dialog/oidc-provider-dialog.component';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { ToastService } from '../../../../services/toast.service';
import { RouterLink } from '@angular/router';
import { PageHeaderComponent } from '../../../../components/page-header/page-header.component';

/**
 * `/settings/sign-in`: whether people may use passkeys (ADR 0054) and the OpenID Connect providers
 * they can sign in with (ADR 0053).
 */
@Component({
  selector: 'app-sign-in-settings-page',
  imports: [PageHeaderComponent, RouterLink, SkeletonComponent, LoadErrorComponent, IconComponent],
  templateUrl: './sign-in-settings-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SignInSettingsPageComponent {
  private readonly toasts = inject(ToastService);
  private readonly service = inject(OidcProvidersService);
  private readonly dialogs = inject(DialogService);
  private readonly dialog = inject(Dialog);
  private readonly settingsService = inject(ServerSettingsService);

  protected readonly providers = this.service.providers();
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly settings = this.settingsService.settings();
  protected readonly passkeysSaving = signal(false);
  protected readonly passkeysError = signal<string | null>(null);

  /** Turns passkeys on or off for everyone; turning them off asks first, since it can lock people out. */
  protected async setPasskeys(input: HTMLInputElement): Promise<void> {
    const enabled = input.checked;
    if (!enabled) {
      const confirmed = await this.dialogs.confirm({
        title: 'Turn passkeys off?',
        message:
          'Nobody can sign in with a passkey or add one until you turn them on again. Users who sign in only with passkeys need a password (set one in Users) or a connected provider. Their passkeys are kept.',
        confirmLabel: 'Turn passkeys off',
        danger: true,
      });
      if (!confirmed) {
        input.checked = true;
        return;
      }
    }
    this.passkeysSaving.set(true);
    this.passkeysError.set(null);
    try {
      const saved = await this.settingsService.update({ passkeysEnabled: enabled });
      this.settings.set(saved);
      this.toasts.show(
        saved.passkeysEnabled
          ? 'Passkeys are on. People can sign in with them and add them on their account page.'
          : 'Passkeys are off. The sign-in and account pages no longer offer them.',
      );
    } catch (error) {
      input.checked = !enabled;
      this.passkeysError.set(apiErrorMessage(error, 'Could not save the setting.'));
    } finally {
      this.passkeysSaving.set(false);
    }
  }

  protected async edit(provider: OidcProvider | null): Promise<void> {
    const ref = this.dialog.open<OidcProvider, OidcProviderDialogData>(
      OidcProviderDialogComponent,
      {
        data: { provider, redirectUri: this.providers.value()?.redirectUri ?? '' },
        ariaLabelledBy: 'oidc-provider-title',
      },
    );
    const saved = await firstValueFrom(ref.closed);
    if (saved) {
      this.error.set(null);
      this.toasts.show(provider ? `Saved ${saved.name}.` : `Added ${saved.name}.`);
      this.providers.reload();
    }
  }

  protected async delete(provider: OidcProvider): Promise<void> {
    const confirmed = await this.dialogs.confirm({
      title: `Delete ${provider.name}?`,
      message:
        provider.connectedUsers > 0
          ? `${provider.connectedUsers} user(s) are connected to it and can no longer sign in with it. Users without a password or passkey need an admin to set a password for them.`
          : 'People can no longer sign in with it.',
      confirmLabel: 'Delete provider',
      danger: true,
    });
    if (!confirmed) {
      return;
    }
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.service.delete(provider.id);
      this.toasts.show(`Deleted ${provider.name}.`);
      this.providers.reload();
    } catch (error) {
      this.error.set(apiErrorMessage(error, `Could not delete ${provider.name}.`));
    } finally {
      this.busy.set(false);
    }
  }
}
