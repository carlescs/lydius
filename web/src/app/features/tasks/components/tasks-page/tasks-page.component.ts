import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  signal,
} from '@angular/core';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { PageHeaderComponent } from '../../../../components/page-header/page-header.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { WhenPipe } from '../../../../pipes/when.pipe';
import { ScheduledTask, ScheduledTaskState } from '../../models/scheduled-task.model';
import { ScheduledTasksService } from '../../services/scheduled-tasks.service';

/** A task this long past its planned run is not being run: the worker is probably down. */
export const OVERDUE_AFTER_MS = 5 * 60_000;

const CLOCK_TICK_MS = 30_000;

const STATE_LABELS: Readonly<Record<ScheduledTaskState, string>> = {
  running: 'Running',
  failed: 'Failed',
  overdue: 'Overdue',
  ok: 'Succeeded',
  waiting: 'Waiting',
};

const STATE_CLASSES: Readonly<Record<ScheduledTaskState, string>> = {
  running: 'bg-primary text-on-primary',
  failed: 'bg-danger-soft text-danger',
  overdue: 'bg-severity-medium/25 text-fg',
  ok: 'bg-success-soft text-success',
  waiting: 'bg-surface-muted text-fg-muted',
};

/** What a run took, such as "45 s" or "3 min 20 s"; empty when it has not finished. */
export function formatDuration(startedAt: string | null, finishedAt: string | null): string {
  if (!startedAt || !finishedAt) return '';
  const ms = new Date(finishedAt).getTime() - new Date(startedAt).getTime();
  if (!Number.isFinite(ms) || ms < 0) return '';
  const seconds = Math.round(ms / 1000);
  if (seconds < 1) return 'under a second';
  if (seconds < 60) return `${seconds} s`;
  const minutes = Math.floor(seconds / 60);
  if (minutes < 60) return `${minutes} min ${seconds % 60} s`;
  return `${Math.floor(minutes / 60)} h ${minutes % 60} min`;
}

/** How often a task runs, such as "every hour" or "every 15 minutes". */
export function formatInterval(seconds: number): string {
  if (seconds <= 0) return '';
  const unit = (value: number, name: string) =>
    value === 1 ? `every ${name}` : `every ${value} ${name}s`;
  if (seconds % 86_400 === 0) return unit(seconds / 86_400, 'day');
  if (seconds % 3_600 === 0) return unit(seconds / 3_600, 'hour');
  if (seconds % 60 === 0) return unit(seconds / 60, 'minute');
  return unit(seconds, 'second');
}

/**
 * `/tasks`: what the worker's scheduled jobs (advisory sync, retention cleanup) are doing, live (ADR 0066).
 * The worker records each run in the database and announces it; the API pushes a live update and the
 * list reloads.
 */
@Component({
  selector: 'app-tasks-page',
  imports: [PageHeaderComponent, LoadErrorComponent, SkeletonComponent, WhenPipe],
  templateUrl: './tasks-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TasksPageComponent {
  protected readonly tasks = inject(ScheduledTasksService).tasks();

  /** Moves on now and then, so a task that never reports back turns "overdue" without a reload. */
  private readonly now = signal(Date.now());

  protected readonly rows = computed(() =>
    (this.tasks.hasValue() ? this.tasks.value() : []).map((task) => {
      const state = this.stateOf(task);
      return {
        task,
        state,
        label: STATE_LABELS[state],
        badgeClass: STATE_CLASSES[state],
        interval: formatInterval(task.intervalSeconds),
        duration: formatDuration(task.lastStartedAt, task.lastFinishedAt),
      };
    }),
  );

  constructor() {
    const timer = setInterval(() => this.now.set(Date.now()), CLOCK_TICK_MS);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }

  private stateOf(task: ScheduledTask): ScheduledTaskState {
    if (task.status === 'Running') return 'running';
    if (task.lastOutcome === 'Failed') return 'failed';
    if (task.nextRunAt && this.now() - new Date(task.nextRunAt).getTime() > OVERDUE_AFTER_MS) {
      return 'overdue';
    }
    return task.lastOutcome === 'Succeeded' ? 'ok' : 'waiting';
  }
}
