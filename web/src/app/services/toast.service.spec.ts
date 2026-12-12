import { TestBed } from '@angular/core/testing';
import { ToastService } from './toast.service';

describe('ToastService', () => {
  afterEach(() => vi.useRealTimers());

  it('shows a toast until it times out or is closed', () => {
    vi.useFakeTimers();
    const toasts = TestBed.inject(ToastService);

    toasts.show('Saved.');
    toasts.show('Could not save.', 'error');
    expect(toasts.toasts().map((t) => [t.message, t.tone])).toEqual([
      ['Saved.', 'success'],
      ['Could not save.', 'error'],
    ]);

    toasts.dismiss(toasts.toasts()[1].id);
    expect(toasts.toasts().map((t) => t.message)).toEqual(['Saved.']);

    vi.advanceTimersByTime(ToastService.duration);
    expect(toasts.toasts()).toEqual([]);
  });

  it('keeps only the latest toasts', () => {
    const toasts = TestBed.inject(ToastService);

    for (let i = 1; i <= ToastService.limit + 1; i++) toasts.show(`Toast ${i}`);

    expect(toasts.toasts().map((t) => t.message)).toEqual(['Toast 2', 'Toast 3', 'Toast 4']);
  });
});
