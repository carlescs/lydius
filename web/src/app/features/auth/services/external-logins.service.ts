import { httpResource } from '@angular/common/http';
import { DOCUMENT, inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiService } from '../../../services/api.service';
import { ExternalLogin, OidcProviderButton } from '../models/external-login.model';

interface StartResponse {
  readonly authorizationUrl: string;
}

/**
 * Sign-in with OpenID Connect providers and the signed-in user's connected provider accounts
 * (ADR 0051). Starting a flow sends the whole page to the provider, which sends it back to the
 * API's callback; the callback redirects to the dashboard.
 */
@Injectable({ providedIn: 'root' })
export class ExternalLoginsService {
  private readonly api = inject(ApiService);
  private readonly document = inject(DOCUMENT);

  /** The providers offered on the sign-in page. Call from an injection context. */
  providers() {
    return httpResource<OidcProviderButton[]>(() => this.api.url('/auth/oidc/providers'), {
      defaultValue: [],
    });
  }

  /** The signed-in user's connected provider accounts. Call from an injection context. */
  logins() {
    return httpResource<ExternalLogin[]>(() => this.api.url('/auth/external-logins'), {
      defaultValue: [],
    });
  }

  /** Goes to the provider to sign in; back on `returnUrl` afterwards. */
  async signIn(providerId: string, returnUrl: string | null): Promise<void> {
    const { authorizationUrl } = await firstValueFrom(
      this.api.post<StartResponse>(`/auth/oidc/${encodeURIComponent(providerId)}/sign-in`, {
        returnUrl,
      }),
    );
    this.leave(authorizationUrl);
  }

  /** Goes to the provider to connect the account the person signs in with there. */
  async connect(providerId: string): Promise<void> {
    const { authorizationUrl } = await firstValueFrom(
      this.api.post<StartResponse>(`/auth/oidc/${encodeURIComponent(providerId)}/connect`, {}),
    );
    this.leave(authorizationUrl);
  }

  /** Disconnects a provider; the user's other sessions end. */
  disconnect(providerId: string): Promise<void> {
    return firstValueFrom(
      this.api.delete<void>(`/auth/external-logins/${encodeURIComponent(providerId)}`),
    );
  }

  /** Replaces the page with the provider's; specs replace this method. */
  leave(url: string): void {
    this.document.location.assign(url);
  }
}
