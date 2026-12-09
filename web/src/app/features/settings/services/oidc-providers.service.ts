import { httpResource } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiService } from '../../../services/api.service';
import { OidcProvider, OidcProviderRequest, OidcProviders } from '../models/oidc-provider.model';

/** OpenID Connect providers, under `/api/admin/oidc-providers` (admins only; ADR 0053). */
@Injectable({ providedIn: 'root' })
export class OidcProvidersService {
  private readonly api = inject(ApiService);

  /** The providers and the redirect URI to register with them. Call from an injection context. */
  providers() {
    return httpResource<OidcProviders>(() => this.api.url('/admin/oidc-providers'));
  }

  create(request: OidcProviderRequest): Promise<OidcProvider> {
    return firstValueFrom(this.api.post<OidcProvider>('/admin/oidc-providers', request));
  }

  update(id: string, request: OidcProviderRequest): Promise<OidcProvider> {
    return firstValueFrom(
      this.api.patch<OidcProvider>(`/admin/oidc-providers/${encodeURIComponent(id)}`, request),
    );
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.api.delete<void>(`/admin/oidc-providers/${encodeURIComponent(id)}`));
  }
}
