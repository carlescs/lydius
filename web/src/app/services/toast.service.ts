import { Injectable, signal } from '@angular/core';

/** A short message about an action that just finished, shown at the corner of the screen. */
export interface Toast {
  readonly id: number;
  readonly message: string;
  readonly tone: 'success' | 'error';
}

/**
 * Confirms actions (saved, added, removed) without moving the page: `ToastOutletComponent` shows the
 * toasts, and each goes away by itself after `duration` ms, or when the user closes it. Errors that
 * need the user's attention stay next to the form instead.
 */
@Injectable({ providedIn: 'root' })
export class ToastService {
  static readonly duration = 5000;
  /** At most this many toasts at once; the oldest go first. */
  static readonly limit = 3;

  private nextId = 1;
  private readonly items = signal<readonly Toast[]>([]);
  readonly toasts = this.items.asReadonly();

  show(message: string, tone: Toast['tone'] = 'success'): void {
    const toast: Toast = { id: this.nextId++, message, tone };
    this.items.update((items) => [...items, toast].slice(-ToastService.limit));
    setTimeout(() => this.dismiss(toast.id), ToastService.duration);
  }

  dismiss(id: number): void {
    this.items.update((items) => items.filter((t) => t.id !== id));
  }
}
