/** An OpenID Connect provider in Settings → Sign-in (`OidcProviderSettings` in the API; ADR 0053). */
export interface OidcProvider {
  readonly id: string;
  /** Shown on the sign-in button ("Sign in with …"). */
  readonly name: string;
  /** The issuer URL; Lydius reads its `/.well-known/openid-configuration`. */
  readonly authority: string;
  readonly clientId: string;
  /** Secrets are never sent back, only whether one is stored. */
  readonly hasClientSecret: boolean;
  readonly scopes: string;
  readonly enabled: boolean;
  /** Creates a Lydius user at the first sign-in of someone not connected yet. */
  readonly autoCreateUsers: boolean;
  readonly createdAt: string;
  readonly connectedUsers: number;
}

/** `GET /api/admin/oidc-providers`. */
export interface OidcProviders {
  /** The redirect URI to register with every provider. */
  readonly redirectUri: string;
  readonly providers: readonly OidcProvider[];
}

/**
 * Body of `POST` and `PATCH /api/admin/oidc-providers`. For an update, fields left out keep their
 * value; `clientSecret: ''` removes the secret (a public client).
 */
export interface OidcProviderRequest {
  readonly name?: string;
  readonly authority?: string;
  readonly clientId?: string;
  readonly clientSecret?: string;
  readonly scopes?: string;
  readonly enabled?: boolean;
  readonly autoCreateUsers?: boolean;
}

export const DEFAULT_OIDC_SCOPES = 'openid profile email';
