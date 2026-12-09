import { Dialog } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { IconComponent } from '../../../../components/icon/icon.component';
import { apiErrorMessage } from '../../../../services/api.service';
import { DialogService } from '../../../../services/dialog.service';
import { OidcProvider } from '../../models/oidc-provider.model';
import { OidcProvidersService } from '../../services/oidc-providers.service';
import {
  OidcProviderDialogComponent,
  OidcProviderDialogData,
} from '../oidc-provider-dialog/oidc-provider-dialog.component';

/** `/settings/sign-in`: the OpenID Connect providers people can sign in with (ADR 0051). */
@Component({
  selector: 'app-sign-in-settings-page',
  imports: [IconComponent],
  templateUrl: './sign-in-settings-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SignInSettingsPageComponent {
  private readonly service = inject(OidcProvidersService);
  private readonly dialogs = inject(DialogService);
  private readonly dialog = inject(Dialog);

  protected readonly providers = this.service.providers();
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);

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
      this.notice.set(provider ? `Saved ${saved.name}.` : `Added ${saved.name}.`);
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
    this.notice.set(null);
    try {
      await this.service.delete(provider.id);
      this.notice.set(`Deleted ${provider.name}.`);
      this.providers.reload();
    } catch (error) {
      this.error.set(apiErrorMessage(error, `Could not delete ${provider.name}.`));
    } finally {
      this.busy.set(false);
    }
  }
}
