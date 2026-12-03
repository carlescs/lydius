import { Injectable } from '@angular/core';

/**
 * The browser's WebAuthn API, behind one small service so components can be tested without it.
 * Options come from the API as JSON and answers go back as `PublicKeyCredential.toJSON()`; the
 * browser's own JSON helpers do the base64url conversions (ADR 0017).
 */
@Injectable({ providedIn: 'root' })
export class WebAuthnService {
  /** Whether this browser can create and use passkeys with the JSON helpers. */
  supported(): boolean {
    return (
      typeof PublicKeyCredential !== 'undefined' &&
      typeof PublicKeyCredential.parseRequestOptionsFromJSON === 'function' &&
      typeof PublicKeyCredential.parseCreationOptionsFromJSON === 'function' &&
      typeof navigator.credentials?.get === 'function'
    );
  }

  /** Whether the browser can offer passkeys in the user name field's autofill. */
  async autofillSupported(): Promise<boolean> {
    if (
      !this.supported() ||
      typeof PublicKeyCredential.isConditionalMediationAvailable !== 'function'
    ) {
      return false;
    }
    try {
      return await PublicKeyCredential.isConditionalMediationAvailable();
    } catch {
      return false;
    }
  }

  /**
   * Asks the browser for a passkey of this site. `autofill` waits for the user to pick one in the
   * user name field's suggestions instead of opening a dialog. Null when the user cancels.
   */
  async get(
    options: PublicKeyCredentialRequestOptionsJSON,
    { autofill = false, signal }: { autofill?: boolean; signal?: AbortSignal } = {},
  ): Promise<AuthenticationResponseJSON | null> {
    const credential = await navigator.credentials
      .get({
        publicKey: PublicKeyCredential.parseRequestOptionsFromJSON(options),
        mediation: autofill ? 'conditional' : undefined,
        signal,
      })
      .catch(rethrowUnlessCancelled);
    return credential instanceof PublicKeyCredential
      ? (credential.toJSON() as AuthenticationResponseJSON)
      : null;
  }

  /** Asks the browser to create a passkey. Null when the user cancels. */
  async create(
    options: PublicKeyCredentialCreationOptionsJSON,
  ): Promise<RegistrationResponseJSON | null> {
    const credential = await navigator.credentials
      .create({ publicKey: PublicKeyCredential.parseCreationOptionsFromJSON(options) })
      .catch(rethrowUnlessCancelled);
    return credential instanceof PublicKeyCredential
      ? (credential.toJSON() as RegistrationResponseJSON)
      : null;
  }
}

/** Browsers report a cancelled or timed-out prompt (and an aborted request) as these errors. */
function rethrowUnlessCancelled(error: unknown): null {
  if (
    error instanceof DOMException &&
    (error.name === 'NotAllowedError' || error.name === 'AbortError')
  ) {
    return null;
  }
  throw error;
}
