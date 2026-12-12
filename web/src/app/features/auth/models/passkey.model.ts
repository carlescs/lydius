/** A passkey of the signed-in user (`PasskeySummary` in the API). */
export interface Passkey {
  /** The credential id, base64url-encoded. */
  readonly id: string;
  readonly name: string;
  readonly createdAt: string;
  readonly lastUsedAt: string | null;
  /** Synced to other devices, for example by a password manager. */
  readonly isBackedUp: boolean;
}

/** The API's limit for a passkey's name. */
export const MAX_PASSKEY_NAME_LENGTH = 100;

/** `GET /api/auth/passkey/status`: whether an admin left passkeys on for this server (ADR 0054). */
export interface PasskeyStatus {
  readonly enabled: boolean;
}
