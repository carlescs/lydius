import { httpResource } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiService } from '../../../services/api.service';
import { LiveUpdatesService } from '../../../services/live-updates.service';
import { ScheduledTask } from '../models/scheduled-task.model';

/** Reads and triggers the worker's scheduled tasks. Call `tasks()` from an injection context; reloads on `tasks` live updates (ADR 0066). */
@Injectable({ providedIn: 'root' })
export class ScheduledTasksService {
  private readonly api = inject(ApiService);
  private readonly live = inject(LiveUpdatesService);

  tasks() {
    return this.live.keepFresh(
      httpResource<readonly ScheduledTask[]>(() => this.api.url('/tasks')),
      (change) => change.kind === 'tasks' || change.kind === 'reconnected',
    );
  }

  run(name: string): Observable<void> {
    return this.api.post<void>(`/tasks/${encodeURIComponent(name)}/run`, {});
  }
}
