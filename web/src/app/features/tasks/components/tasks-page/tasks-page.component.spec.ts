import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { LiveUpdatesService } from '../../../../services/live-updates.service';
import { ScheduledTask } from '../../models/scheduled-task.model';
import { formatDuration, formatInterval, TasksPageComponent } from './tasks-page.component';

function task(overrides: Partial<ScheduledTask> = {}): ScheduledTask {
  const nextRunAt = new Date(Date.now() + 3_600_000).toISOString();
  return {
    name: 'advisory-sync',
    title: 'Advisory sync',
    description: 'Downloads advisories from OSV.',
    status: 'Idle',
    intervalSeconds: 3600,
    lastStartedAt: '2026-12-12T10:00:00Z',
    lastFinishedAt: '2026-12-12T10:01:30Z',
    lastOutcome: 'Succeeded',
    lastSummary: 'NuGet: 3 advisories written',
    lastError: null,
    nextRunAt,
    runRequestedAt: null,
    updatedAt: '2026-12-12T10:01:30Z',
    ...overrides,
  };
}

describe('TasksPageComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<TasksPageComponent>;
  let element: HTMLElement;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [TasksPageComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        // The live connection is covered by LiveUpdatesService's own spec.
        { provide: LiveUpdatesService, useValue: { keepFresh: <R>(resource: R) => resource } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(response: readonly ScheduledTask[] | null): Promise<void> {
    fixture = TestBed.createComponent(TasksPageComponent);
    element = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    TestBed.tick();
    const request = http.expectOne('/api/tasks');
    if (response) request.flush(response);
    else request.flush(null, { status: 500, statusText: 'Server Error' });
    await fixture.whenStable();
  }

  const text = (el: Element | null | undefined) => el?.textContent?.replace(/\s+/g, ' ').trim();
  const row = (name: string) => element.querySelector(`[data-task="${name}"]`)!;
  const state = (name: string) => text(row(name).querySelector('[data-testid="task-state"]'));
  const runButton = (name: string) =>
    row(name).querySelector<HTMLButtonElement>(`[data-testid="run-${name}"]`)!;

  it('shows each task with its last result and schedule', async () => {
    await render([task()]);

    const card = row('advisory-sync');
    expect(text(card.querySelector('h2'))).toBe('Advisory sync');
    expect(text(card)).toContain('Downloads advisories from OSV.');
    expect(text(card)).toContain('Runs every hour.');
    expect(text(card)).toContain('NuGet: 3 advisories written');
    expect(text(card)).toContain('(1 min 30 s)');
    expect(state('advisory-sync')).toBe('Succeeded');
    expect(runButton('advisory-sync').disabled).toBe(false);
    expect(text(runButton('advisory-sync'))).toBe('Run now');
  });

  it('runs a task manually and reloads the list', async () => {
    await render([task()]);

    runButton('advisory-sync').click();
    fixture.detectChanges();
    expect(runButton('advisory-sync').disabled).toBe(true);
    expect(text(runButton('advisory-sync'))).toBe('Requesting…');

    const post = http.expectOne('/api/tasks/advisory-sync/run');
    expect(post.request.method).toBe('POST');
    post.flush(null, { status: 202, statusText: 'Accepted' });
    await fixture.whenStable();
    TestBed.tick();

    http.expectOne('/api/tasks').flush([task({ runRequestedAt: '2026-12-12T10:05:00Z' })]);
    await fixture.whenStable();

    expect(runButton('advisory-sync').disabled).toBe(true);
    expect(text(runButton('advisory-sync'))).toBe('Run requested');
  });

  it('shows an error when a manual run fails to start', async () => {
    await render([task()]);

    runButton('advisory-sync').click();
    const post = http.expectOne('/api/tasks/advisory-sync/run');
    post.flush(
      { detail: 'This task is already running.' },
      { status: 409, statusText: 'Conflict' },
    );
    await fixture.whenStable();

    expect(text(element.querySelector('[role="alert"]'))).toBe('This task is already running.');
    expect(runButton('advisory-sync').disabled).toBe(false);
  });

  it('shows a task that is running now', async () => {
    await render([task({ status: 'Running', nextRunAt: null, lastFinishedAt: null })]);

    expect(state('advisory-sync')).toBe('Running');
    expect(text(row('advisory-sync'))).toContain('Started');
    expect(text(row('advisory-sync'))).toContain('When this run is done');
    expect(runButton('advisory-sync').disabled).toBe(true);
  });

  it('shows why a task failed', async () => {
    await render([
      task({
        lastOutcome: 'Failed',
        lastError: 'HttpRequestException: OSV is down',
        lastSummary: null,
      }),
    ]);

    expect(state('advisory-sync')).toBe('Failed');
    expect(text(row('advisory-sync').querySelector('[role="alert"]'))).toBe(
      'HttpRequestException: OSV is down',
    );
  });

  it('shows a task that has not run yet as waiting', async () => {
    await render([
      task({
        lastStartedAt: null,
        lastFinishedAt: null,
        lastOutcome: null,
        lastSummary: null,
        nextRunAt: null,
      }),
    ]);

    expect(state('advisory-sync')).toBe('Waiting');
    expect(text(row('advisory-sync'))).toContain('Never');
    expect(text(row('advisory-sync'))).toContain('Not planned yet');
  });

  it('warns when a task is long past its planned run', async () => {
    await render([task({ nextRunAt: new Date(Date.now() - 3_600_000).toISOString() })]);

    expect(state('advisory-sync')).toBe('Overdue');
    expect(element.querySelector('[data-testid="task-overdue"]')?.textContent).toContain(
      'Check that the worker is running',
    );
  });

  it('does not warn about a task that is only slightly late', async () => {
    await render([task({ nextRunAt: new Date(Date.now() - 60_000).toISOString() })]);

    expect(state('advisory-sync')).toBe('Succeeded');
    expect(element.querySelector('[data-testid="task-overdue"]')).toBeNull();
  });

  it('says so when the worker has not reported any tasks', async () => {
    await render([]);

    expect(text(element.querySelector('[data-testid="tasks-empty"]'))).toContain(
      'has not reported any tasks',
    );
  });

  it('offers a retry when loading fails', async () => {
    await render(null);

    expect(element.textContent).toContain('Could not load the scheduled tasks.');
    element.querySelector<HTMLButtonElement>('button')!.click();
    TestBed.tick();
    http.expectOne('/api/tasks').flush([task()]);
    await fixture.whenStable();

    expect(state('advisory-sync')).toBe('Succeeded');
  });
});

describe('formatDuration', () => {
  const at = (iso: string) => `2026-12-12T${iso}Z`;

  it('names seconds, minutes and hours', () => {
    expect(formatDuration(at('10:00:00'), at('10:00:00'))).toBe('under a second');
    expect(formatDuration(at('10:00:00'), at('10:00:45'))).toBe('45 s');
    expect(formatDuration(at('10:00:00'), at('10:03:20'))).toBe('3 min 20 s');
    expect(formatDuration(at('10:00:00'), at('12:05:00'))).toBe('2 h 5 min');
  });

  it('is empty without both times, or when they are the wrong way round', () => {
    expect(formatDuration(null, at('10:00:00'))).toBe('');
    expect(formatDuration(at('10:00:00'), null)).toBe('');
    expect(formatDuration(at('10:05:00'), at('10:00:00'))).toBe('');
  });
});

describe('formatInterval', () => {
  it('uses the largest whole unit', () => {
    expect(formatInterval(86_400)).toBe('every day');
    expect(formatInterval(2 * 86_400)).toBe('every 2 days');
    expect(formatInterval(3_600)).toBe('every hour');
    expect(formatInterval(900)).toBe('every 15 minutes');
    expect(formatInterval(90)).toBe('every 90 seconds');
    expect(formatInterval(0)).toBe('');
  });
});
