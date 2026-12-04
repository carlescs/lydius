/** A personal access token of the signed-in user, for the MCP endpoint (`PersonalTokenSummary` in the API; ADR 0031). */
export interface AccessToken {
  readonly id: string;
  readonly name: string;
  /** The token's last four characters. */
  readonly hint: string;
  readonly createdAt: string;
  /** Null for a token that does not expire. */
  readonly expiresAt: string | null;
  readonly lastUsedAt: string | null;
}

/** `GET /api/auth/tokens`. */
export interface AccessTokens {
  /** Whether an admin turned the MCP endpoint on (Settings → Server). */
  readonly mcpEnabled: boolean;
  /** The MCP endpoint's address, to give an assistant. */
  readonly mcpUrl: string;
  /** Newest first. */
  readonly tokens: readonly AccessToken[];
}

/** `POST /api/auth/tokens`: the token itself, shown once. */
export interface CreatedAccessToken {
  readonly token: AccessToken;
  readonly value: string;
}

/** The API's limit for a token's name. */
export const MAX_ACCESS_TOKEN_NAME_LENGTH = 100;

/** Lifetimes offered when making a token; null means it does not expire. */
export const ACCESS_TOKEN_LIFETIMES: readonly {
  readonly days: number | null;
  readonly label: string;
}[] = [
  { days: 30, label: '30 days' },
  { days: 90, label: '90 days' },
  { days: 365, label: '1 year' },
  { days: null, label: 'No expiry' },
];
