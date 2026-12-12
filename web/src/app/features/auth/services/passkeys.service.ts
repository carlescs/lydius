import { httpResource } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiService } from '../../../services/api.service';
import { WebAuthnService } from '../../../services/webauthn.service';
import { Passkey, PasskeyStatus } from '../models/passkey.model';

/** The signed-in user's passkeys, under `/api/auth/passkeys` (ADR 0017). */
@Injectable({ providedIn: 'root' })
export class PasskeysService {
  private readonly api = inject(ApiService);
  private readonly webAuthn = inject(WebAuthnService);

  /** Why passkeys cannot be created on this page, or null when they can. */
  unavailableReason(): string | null {
    return this.webAuthn.unavailableReason();
  }

  /**
   * Whether this server offers passkeys (ADR 0054); undefined until the answer comes. Anyone may
   * ask, signed in or not. Call from an injection context.
   */
  status() {
    return httpResource<PasskeyStatus>(() => this.api.url('/auth/passkey/status'));
  }

  /** The user's passkeys, oldest first. Call from an injection context. */
  passkeys() {
    return httpResource<Passkey[]>(() => this.api.url('/auth/passkeys'), { defaultValue: [] });
  }

  /** Lets the browser create a passkey and registers it. Null when the user cancels. */
  async add(name: string): Promise<Passkey | null> {
    const options = await firstValueFrom(
      this.api.post<PublicKeyCredentialCreationOptionsJSON>('/auth/passkeys/options', {}),
    );
    const credential = await this.webAuthn.create(options);
    if (!credential) {
      return null;
    }
    return firstValueFrom(this.api.post<Passkey>('/auth/passkeys', { name, credential }));
  }

  /** Removes a passkey; the user's other sessions end. */
  remove(id: string): Promise<void> {
    return firstValueFrom(this.api.delete<void>(`/auth/passkeys/${encodeURIComponent(id)}`));
  }
}
