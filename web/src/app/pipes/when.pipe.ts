import { formatDate } from '@angular/common';
import { inject, LOCALE_ID, Pipe, PipeTransform } from '@angular/core';

/**
 * Formats when something happened the same way on every page: "Today, 15:29", "Yesterday, 15:29",
 * "Dec 8, 15:29" this year and "Dec 8, 2025, 15:29" before. Dates without a time (expiry, creation)
 * keep the `mediumDate` format.
 */
@Pipe({ name: 'when' })
export class WhenPipe implements PipeTransform {
  private readonly locale = inject(LOCALE_ID);

  transform(value: string | Date | null | undefined, now: Date = new Date()): string {
    if (!value) return '';
    const date = new Date(value);
    const time = formatDate(date, 'HH:mm', this.locale);
    const days = Math.round((startOfDay(now) - startOfDay(date)) / 86_400_000);
    if (days === 0) return `Today, ${time}`;
    if (days === 1) return `Yesterday, ${time}`;
    const format = date.getFullYear() === now.getFullYear() ? 'MMM d' : 'MMM d, y';
    return `${formatDate(date, format, this.locale)}, ${time}`;
  }
}

function startOfDay(date: Date): number {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate()).getTime();
}
