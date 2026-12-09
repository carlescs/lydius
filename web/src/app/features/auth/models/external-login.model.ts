/** An OpenID Connect provider offered on the sign-in page (`ProviderButton` in the API; ADR 0053). */
export interface OidcProviderButton {
  readonly id: string;
  readonly name: string;
}

/** A provider account connected to the signed-in user (`ExternalLoginSummary` in the API). */
export interface ExternalLogin {
  readonly providerId: string;
  readonly providerName: string;
  /** The email (or name) the provider gave at the last sign-in. */
  readonly email: string | null;
  readonly createdAt: string;
  readonly lastUsedAt: string | null;
}

/** What the callback says went wrong (`?oidcError=`), as people read it. */
export const OIDC_ERRORS: Readonly<Record<string, string>> = {
  expired: 'The sign-in took too long or was already used. Try again.',
  cancelled: 'The sign-in was cancelled at the provider.',
  failed:
    'The provider’s answer could not be verified. Try again, or ask an admin to check the server log.',
  unavailable: 'This sign-in provider is no longer available.',
  'not-connected':
    'No Lydius account is connected to this provider account. Sign in another way and connect it from your account page, or ask an admin.',
  'name-taken':
    'A Lydius user with this name already exists. If it is you, sign in another way and connect the provider from your account page.',
  'connected-to-other': 'This provider account is already connected to another Lydius user.',
  'already-connected':
    'Your account is already connected to another account at this provider. Disconnect it first.',
};

export function oidcErrorMessage(code: string | undefined): string | null {
  return code ? (OIDC_ERRORS[code] ?? 'Could not sign in with the provider.') : null;
}
