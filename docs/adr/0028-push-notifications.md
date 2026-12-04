# 0028 — Push notifications on users' devices

Status: accepted (M7). Builds on ADR 0022 (installable dashboard).

## Context

The dashboard can be installed as an app (ADR 0022), but people only learn that a quality gate failed when they open it or read the pull request. A notification on their phone or computer is the natural way to hear about a failure on a main branch. Browsers have one standard for that, Web Push, which also works for the dashboard installed on Android, desktop and (from iOS 16.4) the iPhone Home Screen, with no app store app and no third-party service.

## Decision

- **Events, chosen where a notification earns its interruption:**
  - The quality gate **fails on a project's main branch** (new critical or high issues landed). On by default.
  - The quality gate **fails on a merge request**. Off by default: it is noisy for everyone but the author, and Lydius does not know who that is.
  - Nothing else: passing gates and other branches stay quiet. A gate that "recovers" is not news, because the gate counts *new* issues and the next scan usually passes even when the issue is still there.
  - Each user picks the events on the Account page (`users.NotifyMainGateFailed`, `users.NotifyMergeRequestGateFailed`), through `PUT /api/auth/preferences` (`{ "notifications": { "mainGateFailed": false } }`; only fields given change). The session's `CurrentUser.notifications` carries them.
- **Devices:** `push_subscriptions` holds a browser's endpoint (unique), its P-256 key and auth secret, a name ("Chrome on Android") and the user. `GET/POST /api/auth/push/subscriptions`, `DELETE /api/auth/push/subscriptions/{id}`, `POST /api/auth/push/test` and `GET /api/auth/push/key` are for signed-in users. A browser registered again by someone else moves to them, so a shared device does not keep notifying its previous user. At most 20 devices per user.
- **Server key (VAPID):** generated on first use and stored in `web_push_keys` (one row), like the setup token (ADR 0013), so every replica signs with it and subscriptions survive restarts. The VAPID subject is `Lydius:WebPush:Subject` (a `mailto:` or `https:` URL), else `Lydius:PublicUrl`, else the dashboard's URL. Apple's push service rejects `localhost` subjects, so set one of them in real deployments.
- **No new dependency:** encryption (RFC 8291, `aes128gcm`) and the VAPID token (RFC 8292) use .NET's `ECDiffieHellman`, `HKDF`, `AesGcm` and `ECDsa` (`Notifications/WebPushCrypto.cs`). Tests decrypt as a browser would. The output was also checked once against Mozilla's `http_ece` reference implementation.
- **Only known push services:** the endpoint comes from the browser, so without a check a signed-in user could make the server send requests to internal addresses (SSRF). Endpoints must be HTTPS on the default port, on Google's, Mozilla's, Apple's or Microsoft's push hosts (or their subdomains). `Lydius:WebPush:AllowedHosts` replaces the list for other browsers or a self-hosted push service.
- **Sending:** the upload endpoint queues a failed analysis in memory, and a background service (`PushNotificationWorker`) sends the notification, so the CLI never waits for push services. Messages have a 24-hour TTL and `Urgency: high`. A tag per project and branch means a newer failure replaces the older one on the device. A `404`/`410` from the push service deletes the subscription. A notification still queued when the API stops is lost, which is acceptable for an alert.
- **Dashboard:** a **Notifications** card on the Account page, through `PushNotificationsService`. It turns notifications on for this device (Angular's `SwPush` subscribes with the server key, then the subscription is registered), lists the user's devices ("this device" marked; others removed after a confirmation), sends a test and saves the events. It explains when the device cannot get notifications: iPhone or iPad not added to the Home Screen, no service worker (dev server, plain HTTP), or permission blocked. The payload uses Angular's service worker format (`notification.data.onActionClick`), so tapping a notification opens or focuses the dashboard on the analysis without extra worker code.

## Consequences

- Notifications need the production build over HTTPS (or `localhost`), as the service worker does (ADR 0022).
- Every user sees every project, so every user who keeps the default hears about every main-branch failure. Per-project choices (follow or mute a project) can go into the same preferences later.
- Advisories published after a scan that affect a main branch's dependencies are an obvious next event. They need the worker to match newly synced advisories against stored dependencies first.
