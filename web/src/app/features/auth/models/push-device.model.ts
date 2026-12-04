/** A browser that receives the signed-in user's push notifications (`SubscriptionSummary` in the API). */
export interface PushDevice {
  readonly id: string;
  readonly name: string;
  /** The push service URL; matches `PushSubscription.endpoint` in the browser it belongs to. */
  readonly endpoint: string;
  readonly createdAt: string;
  readonly lastSentAt: string | null;
}

/** Answer of `POST /api/auth/push/test`. */
export interface PushTestResult {
  readonly devices: number;
  readonly delivered: number;
}
