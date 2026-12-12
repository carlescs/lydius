# 0066 — Monitoring the worker's scheduled tasks

Status: accepted

## Context

The worker (`Lydius.Worker`) runs the advisory sync (ADR 0004) and the retention cleanup (ADR 0037, 0061) on a schedule. It has no web server and nothing in the dashboard showed whether these jobs ran, failed or were stuck: people had to read the worker's log. The live updates of ADR 0056 only covered changes made by the API process and said the worker "publishes nothing yet".

## Decision

- **State in the database.** One row per task in `scheduled_tasks` (`ScheduledTask`): title, description, interval, status (`Idle`/`Running`), the latest run's start, finish, outcome (`Succeeded`/`Failed`), summary and error, and the planned next run. The worker owns the rows; the API only reads them. Only the latest run is kept, not a history.
- **`ScheduledTaskReporter` in the worker** records a task when it registers at startup, when a run starts, and when it succeeds or fails. A run found `Running` at startup was cut short by a restart and is marked failed. Reporting never throws: a task must not fail because its state could not be saved.
- **Worker to API through PostgreSQL `LISTEN/NOTIFY`.** After saving, the worker sends `pg_notify('lydius_tasks', <task name>)` (`ScheduledTaskNotifications`). The API's `ScheduledTaskListener` holds one dedicated, unpooled connection that listens on the channel (with keep-alive, and a retry every 5 s when the database is unreachable) and publishes a `tasks` change through `LiveUpdates` (ADR 0056). This is the backplane that ADR 0056 asked for, for this one channel: it also works with several API replicas, since each one listens. Nothing travels in the notification or the live event beyond a name or a kind; the dashboard reads the state through the API.
- **Notifications are not queued.** After (re)connecting, the listener publishes once, so dashboards read the state again; the Angular app also refreshes everything after a reconnect.
- **`GET /api/tasks`** lists the tasks. It is for admins only (`AdminPolicy`): a signed-in admin or the admin key; other signed-in users get 403.
- **The Tasks page** (`/tasks`, "Tasks" in the sidebar) is for admins only: `adminGuard` sends other users to the overview and the sidebar shows the link to admins only. It shows each task with its status, last run (and how long it took), next run and result or error. `ScheduledTasksService` wraps the resource in `LiveUpdatesService.keepFresh`, reloading on `tasks` and `reconnected` changes only. A task idle for more than five minutes after its planned run shows as "Overdue" with a hint to check the worker, so a worker that is down is noticed even though it can no longer report anything.
- **Adding a task:** add a `ScheduledTaskDefinition`, register it at the start of its worker and report each run, as `AdvisorySyncWorker` does.

## Consequences

- The worker and the API still share only the database; no new service, port or package is needed.
- A worker that dies without a trace leaves its last state; the "overdue" hint and `updatedAt` are the only signs.
- Without a history, a run that failed and was followed by a success is not visible any more. A runs table could be added later.
