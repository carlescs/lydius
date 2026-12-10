import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { IconComponent } from '../../../../components/icon/icon.component';
import { apiErrorMessage } from '../../../../services/api.service';
import { DialogService } from '../../../../services/dialog.service';
import {
  ExternalLogin,
  oidcErrorMessage,
  OidcProviderButton,
} from '../../models/external-login.model';
import { ExternalLoginsService } from '../../services/external-logins.service';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { ToastService } from '../../../../services/toast.service';
import { WhenPipe } from '../../../../pipes/when.pipe';

/**
 * The signed-in user's accounts at OpenID Connect providers (ADR 0053): connect one, so it signs
 * in as this user, or disconnect it. Shown only while an admin has set up a provider or the user
 * has a connection.
 */
@Component({
  selector: 'app-connected-accounts-card',
  imports: [WhenPipe, LoadErrorComponent, DatePipe, IconComponent],
  templateUrl: './connected-accounts-card.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ConnectedAccountsCardComponent {
  private readonly toasts = inject(ToastService);
  private readonly service = inject(ExternalLoginsService);
  private readonly dialogs = inject(DialogService);

  /** Why connecting failed (`?oidcError=`, set by the API's callback). */
  readonly oidcError = input<string>();
  /** The provider just connected (`?oidcConnected=`). */
  readonly oidcConnected = input<string>();

  protected readonly providers = this.service.providers();
  protected readonly logins = this.service.logins();
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly visible = computed(
    () => this.providers.value().length > 0 || this.logins.value().length > 0,
  );
  /** Providers the user has no connection to yet. */
  protected readonly unconnected = computed(() => {
    const connected = new Set(this.logins.value().map((l) => l.providerId));
    return this.providers.value().filter((p) => !connected.has(p.id));
  });
  protected readonly callbackError = computed(() => oidcErrorMessage(this.oidcError()));
  protected readonly callbackNotice = computed(() => {
    const id = this.oidcConnected();
    const login = id ? this.logins.value().find((l) => l.providerId === id) : undefined;
    return login ? `Connected to ${login.providerName}. You can now sign in with it.` : null;
  });

  protected async connect(provider: OidcProviderButton): Promise<void> {
    this.start();
    try {
      await this.service.connect(provider.id);
    } catch (error) {
      this.error.set(apiErrorMessage(error, `Could not connect ${provider.name}.`));
      this.busy.set(false);
    }
  }

  protected async disconnect(login: ExternalLogin): Promise<void> {
    const confirmed = await this.dialogs.confirm({
      title: `Disconnect ${login.providerName}?`,
      message: `You will no longer be able to sign in with ${login.providerName}, and your other sessions will be signed out.`,
      confirmLabel: 'Disconnect',
      danger: true,
    });
    if (!confirmed) {
      return;
    }
    this.start();
    try {
      await this.service.disconnect(login.providerId);
      this.toasts.show(`Disconnected ${login.providerName}.`);
      this.logins.reload();
    } catch (error) {
      this.error.set(apiErrorMessage(error, `Could not disconnect ${login.providerName}.`));
    } finally {
      this.busy.set(false);
    }
  }

  private start(): void {
    this.busy.set(true);
    this.error.set(null);
  }
}
