import { Provider } from '@angular/core';
import { WebAuthnService } from '../services/webauthn.service';

/**
 * A stand-in for the browser's WebAuthn API: `get` and `create` answer with `credential` (null
 * acts like the user cancelling the browser's prompt) and record the options they were given.
 */
export class FakeWebAuthn {
  isSupported = true;
  hasAutofill = false;
  credential: Record<string, unknown> | null = { id: 'cred-1', type: 'public-key' };
  /** When set, `get` and `create` fail with it, as the browser does. */
  error?: unknown;
  readonly requests: { options: unknown; autofill?: boolean; signal?: AbortSignal }[] = [];
  /** Picks `credential` in the latest autofill request's suggestions, as the user would. */
  pickFromAutofill: () => void = () => {
    throw new Error('No autofill request is pending.');
  };

  unavailableReason(): string | null {
    return this.isSupported ? null : 'This browser cannot create passkeys.';
  }

  supported(): boolean {
    return this.isSupported;
  }

  autofillSupported(): Promise<boolean> {
    return Promise.resolve(this.hasAutofill);
  }

  get(
    options: unknown,
    { autofill, signal }: { autofill?: boolean; signal?: AbortSignal } = {},
  ): Promise<unknown> {
    this.requests.push({ options, autofill, signal });
    if (autofill) {
      // Like the browser: wait until the user picks a passkey, or the request is aborted.
      return new Promise((resolve) => {
        if (signal?.aborted) {
          resolve(null);
          return;
        }
        this.pickFromAutofill = () => resolve(this.credential);
        signal?.addEventListener('abort', () => resolve(null));
      });
    }
    return this.error ? Promise.reject(this.error) : Promise.resolve(this.credential);
  }

  create(options: unknown): Promise<unknown> {
    this.requests.push({ options });
    return this.error ? Promise.reject(this.error) : Promise.resolve(this.credential);
  }
}

/** Provides a `FakeWebAuthn` as the `WebAuthnService`; inject `FakeWebAuthn` to configure it. */
export function provideFakeWebAuthn(): Provider[] {
  return [FakeWebAuthn, { provide: WebAuthnService, useExisting: FakeWebAuthn }];
}
