import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { LiveChange, LiveUpdatesService } from '../../../services/live-updates.service';
import { ScheduledTasksService } from './scheduled-tasks.service';

describe('ScheduledTasksService', () => {
  let relevant: (change: LiveChange) => boolean;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: LiveUpdatesService,
          useValue: {
            keepFresh: <R>(resource: R, filter: (change: LiveChange) => boolean) => {
              relevant = filter;
              return resource;
            },
          },
        },
      ],
    });
  });

  it('reads the tasks from the API', async () => {
    const http = TestBed.inject(HttpTestingController);
    const tasks = TestBed.runInInjectionContext(() =>
      TestBed.inject(ScheduledTasksService).tasks(),
    );
    TestBed.tick();

    http.expectOne('/api/tasks').flush([]);

    await vi.waitFor(() => {
      TestBed.tick();
      expect(tasks.value()).toEqual([]);
    });
  });

  it('reloads for task changes and after a reconnect, not for other changes', () => {
    TestBed.runInInjectionContext(() => TestBed.inject(ScheduledTasksService).tasks());

    expect(relevant({ kind: 'tasks', projectId: null })).toBe(true);
    expect(relevant({ kind: 'reconnected', projectId: null })).toBe(true);
    expect(relevant({ kind: 'analysis', projectId: 'p1' })).toBe(false);
    expect(relevant({ kind: 'settings', projectId: null })).toBe(false);
  });

  it('requests a manual run of a task', () => {
    const http = TestBed.inject(HttpTestingController);
    const service = TestBed.inject(ScheduledTasksService);
    let completed = false;
    service.run('advisory-sync').subscribe(() => {
      completed = true;
    });

    const req = http.expectOne('/api/tasks/advisory-sync/run');
    expect(req.request.method).toBe('POST');
    req.flush(null, { status: 202, statusText: 'Accepted' });
    expect(completed).toBe(true);
  });
});
