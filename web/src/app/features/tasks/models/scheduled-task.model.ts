/** Whether a task is running now or waiting for its next run. */
export type ScheduledTaskStatus = 'Idle' | 'Running';

/** How a task's latest finished run ended. */
export type ScheduledTaskOutcome = 'Succeeded' | 'Failed';

/** One task the worker runs on a schedule, as `GET /api/tasks` returns it (ADR 0066). */
export interface ScheduledTask {
  /** Stable identifier, such as `advisory-sync`. */
  readonly name: string;
  readonly title: string;
  readonly description: string;
  readonly status: ScheduledTaskStatus;
  /** Time between runs after a success. */
  readonly intervalSeconds: number;
  readonly lastStartedAt: string | null;
  readonly lastFinishedAt: string | null;
  /** Null until the task finished a run. */
  readonly lastOutcome: ScheduledTaskOutcome | null;
  readonly lastSummary: string | null;
  readonly lastError: string | null;
  /** When the worker plans the next run; null while it runs. */
  readonly nextRunAt: string | null;
  /** When an admin asked to run this task right away; cleared when the run starts. */
  readonly runRequestedAt: string | null;
  /** The last time the worker touched the task. */
  readonly updatedAt: string;
}

/** How a task is doing, for its badge. */
export type ScheduledTaskState = 'running' | 'failed' | 'overdue' | 'ok' | 'waiting';
