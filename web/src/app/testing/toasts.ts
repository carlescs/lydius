import { TestBed } from '@angular/core/testing';
import { ToastService } from '../services/toast.service';

/** The messages of the toasts shown, one per line: actions confirm with a toast, not on the page. */
export function toastMessages(): string {
  return TestBed.inject(ToastService)
    .toasts()
    .map((t) => t.message)
    .join('\n');
}
