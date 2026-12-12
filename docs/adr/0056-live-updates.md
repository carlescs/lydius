# 0056 — Live updates with SignalR

Status: accepted

## Context

The dashboard fetched data when a page opened. After a CI upload, a dismissed issue or a changed quality gate, people had to reload to see the new overview tiles, project trends or analysis.

## Decision

- **SignalR hub at `/api/live`**, part of ASP.NET Core (no new server package). It lives under `/api`, so existing proxy rules for the API (and the dev proxy, now with `ws: true`) already cover it. The Angular app uses `@microsoft/signalr`, loaded on demand after sign-in.
- **Events are invalidations, not data.** The server sends `changed { kind, projectId }` (`analysis`, `issues`, `project`, `settings`, `tasks`; `projectId` null when it concerns every project). The dashboard refetches through the normal API, so every check the API makes on a read still applies and no result data travels over the hub.
- **Who and what:** only signed-in users (session cookie, so passwords, passkeys and OpenID Connect all work: they all end in the same session). Project tokens, personal tokens and the admin key are refused. Every user can read every project (ADR 0015), so all connected users get all events; there is nothing per project to scope. If project membership arrives, publish to per-project groups instead.
- **Published after the change is saved**: analysis upload, dismiss and reopen, project create/update/delete, server settings. A failed publish is logged and never fails the request.
- **Client:** `LiveUpdatesService` connects while a user is signed in and stops on sign-out. It collects bursts of events for 300 ms, then bumps a revision. `keepFresh(resource)` (used by the projects, analyses and overview services) calls `reload()`, which keeps the current data on screen while it refreshes. After a reconnect everything refreshes, since events may have been missed.
- **Reverse proxies:** SignalR negotiates WebSockets, then server-sent events, then long polling, so pages still update when a proxy blocks upgrades. For WebSockets, proxies need the `Upgrade` and `Connection` headers forwarded (nginx: `proxy_http_version 1.1; proxy_set_header Upgrade $http_upgrade; proxy_set_header Connection "upgrade";`; Synology: add the WebSocket headers in the reverse proxy rule's custom headers) and a read timeout above the 15 s keep-alive.

## Consequences

- Events come from the API process that handled the change. With several API replicas, a client only hears changes made on its own replica until a backplane (for example PostgreSQL `LISTEN/NOTIFY`) is added. The worker's scheduled tasks reach the hub through PostgreSQL `LISTEN/NOTIFY` (ADR 0066).
- A signed-out session keeps its connection until the dashboard stops it or reconnects; events carry only ids and kinds, never data.
