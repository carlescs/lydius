import { HttpErrorResponse } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { apiErrorMessage } from './api.service';

/**
 * The browser's WebAuthn API, behind one small service so components can be tested without it.
 * Options come from the API as JSON and answers go back as `PublicKeyCredential.toJSON()`; the
 * browser's own JSON helpers do the base64url conversions (ADR 0017).
 */
@Injectable({ providedIn: 'root' })
export class WebAuthnService {
  /**
   * Why passkeys cannot be used on this page, or null when they can. Browsers only offer passkeys
   * on secure pages (HTTPS, or localhost) reached by a host name: never on an IP address.
   */
  unavailableReason(): string | null {
    if (!window.isSecureContext) {
      return 'Passkeys need a secure connection. Open the dashboard over https:// (or on localhost).';
    }
    if (isIpAddress(location.hostname)) {
      return `Passkeys need a host name, not an IP address. ${hostNameHint()}`;
    }
    const hasApi =
      typeof PublicKeyCredential !== 'undefined' &&
      typeof PublicKeyCredential.parseRequestOptionsFromJSON === 'function' &&
      typeof PublicKeyCredential.parseCreationOptionsFromJSON === 'function' &&
      typeof navigator.credentials?.get === 'function';
    return hasApi ? null : 'This browser cannot create passkeys. Try an up-to-date browser.';
  }

  /** Whether passkeys can be created and used on this page. */
  supported(): boolean {
    return this.unavailableReason() === null;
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

/**
 * A message for a failed passkey request: what the browser objected to, or the API's error. When
 * the server fails without details, the message names the status so its log can be checked.
 */
export function passkeyErrorMessage(error: unknown, fallback: string): string {
  if (error instanceof DOMException) {
    switch (error.name) {
      case 'SecurityError':
        return [
          `The browser refused the passkey request: ${error.message}`,
          "Passkeys only work on the dashboard's own host name, over HTTPS or on localhost.",
          hostNameHint() || 'Behind a reverse proxy, set Lydius:PublicUrl to the public address.',
        ].join(' ');
      case 'InvalidStateError':
        return 'This device already holds a passkey for your account.';
      case 'NotSupportedError':
        return 'This device cannot create a passkey that checks who you are (PIN, fingerprint or face).';
      default:
        return `${fallback} The browser said: ${error.name}: ${error.message}`;
    }
  }
  if (error instanceof HttpErrorResponse && error.status >= 500) {
    return apiErrorMessage(
      error,
      `${fallback} The server answered ${error.status}; its log says why.`,
    );
  }
  return apiErrorMessage(error, fallback);
}

/** IPv4 dotted quads and IPv6 addresses, as `location.hostname` shows them. */
function isIpAddress(hostName: string): boolean {
  return /^\d{1,3}(\.\d{1,3}){3}$/.test(hostName) || hostName.includes(':');
}

/** For a loopback address, the same page on localhost, which passkeys accept. */
function hostNameHint(): string {
  if (!/^(127\.\d+\.\d+\.\d+|\[::1\])$/.test(location.hostname)) {
    return '';
  }
  const url = new URL(location.href);
  url.hostname = 'localhost';
  return `Open ${url.origin} instead.`;
}
