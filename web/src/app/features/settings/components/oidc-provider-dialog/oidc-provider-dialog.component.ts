import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { apiErrorMessage } from '../../../../services/api.service';
import {
  DEFAULT_OIDC_SCOPES,
  OidcProvider,
  OidcProviderRequest,
} from '../../models/oidc-provider.model';
import { OidcProvidersService } from '../../services/oidc-providers.service';

/** What the dialog edits: a provider, or `null` to add one, and the redirect URI to register. */
export interface OidcProviderDialogData {
  readonly provider: OidcProvider | null;
  readonly redirectUri: string;
}

/**
 * Adds or edits an OpenID Connect provider (ADR 0053). The server checks the issuer's discovery
 * document before saving. Closes with the saved provider; errors stay in the dialog.
 */
@Component({
  selector: 'app-oidc-provider-dialog',
  imports: [ReactiveFormsModule],
  templateUrl: './oidc-provider-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'dialog-panel' },
})
export class OidcProviderDialogComponent {
  private readonly service = inject(OidcProvidersService);
  protected readonly ref = inject<DialogRef<OidcProvider>>(DialogRef);
  protected readonly data = inject<OidcProviderDialogData>(DIALOG_DATA);
  protected readonly provider = this.data.provider;

  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    name: [this.provider?.name ?? '', [Validators.required, Validators.maxLength(100)]],
    authority: [this.provider?.authority ?? '', [Validators.required, Validators.maxLength(500)]],
    clientId: [this.provider?.clientId ?? '', [Validators.required, Validators.maxLength(200)]],
    /** Empty keeps the stored secret when editing. */
    clientSecret: [''],
    /** A public client: no secret, PKCE only. */
    publicClient: [this.provider ? !this.provider.hasClientSecret : false],
    scopes: [this.provider?.scopes ?? DEFAULT_OIDC_SCOPES],
    enabled: [this.provider?.enabled ?? true],
    autoCreateUsers: [this.provider?.autoCreateUsers ?? true],
  });

  protected async save(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    // A public client has no secret; an empty one otherwise keeps the stored secret.
    const secret = value.publicClient ? '' : value.clientSecret.trim();
    const request: OidcProviderRequest = {
      name: value.name.trim(),
      authority: value.authority.trim(),
      clientId: value.clientId.trim(),
      scopes: value.scopes.trim() || DEFAULT_OIDC_SCOPES,
      enabled: value.enabled,
      autoCreateUsers: value.autoCreateUsers,
      ...(value.publicClient || secret ? { clientSecret: secret } : {}),
    };
    this.submitting.set(true);
    this.error.set(null);
    try {
      const saved = this.provider
        ? await this.service.update(this.provider.id, request)
        : await this.service.create(request);
      this.ref.close(saved);
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'Could not save the provider.'));
    } finally {
      this.submitting.set(false);
    }
  }
}
