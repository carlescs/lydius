/**
 * Helpers shared by the chart components: clean axis ticks, compact numbers and the width of the
 * element a chart is drawn in.
 */
import { afterNextRender, DestroyRef, ElementRef, inject, signal, Signal } from '@angular/core';

/** Round tick values from 0 up to at least `max`: 0, 5, 10… or 0, 200, 400… (about `count` steps). */
export function niceTicks(max: number, count = 4): number[] {
  if (!(max > 0)) {
    return [0, 1];
  }
  const raw = max / count;
  const magnitude = 10 ** Math.floor(Math.log10(raw));
  const step =
    [1, 2, 2.5, 5, 10].map((m) => m * magnitude).find((s) => s >= raw && Number.isInteger(s)) ??
    10 * magnitude;
  const ticks: number[] = [];
  for (let value = 0; value < max + step; value += step) {
    ticks.push(value);
    if (value >= max) break;
  }
  return ticks;
}

/**
 * Round tick values around `min`…`max` (about `count` steps), for an axis zoomed to the data:
 * 60, 65, 70, 75 for values from 61.2 to 74. Steps may be fractions (0.5, 2.5).
 */
export function niceRange(min: number, max: number, count = 4): number[] {
  if (!(max > min)) {
    [min, max] = [min - 1, max + 1];
  }
  const raw = (max - min) / count;
  const magnitude = 10 ** Math.floor(Math.log10(raw));
  const step = [1, 2, 2.5, 5, 10].map((m) => m * magnitude).find((s) => s >= raw) ?? 10 * magnitude;
  const round = (value: number) => Math.round(value * 1e9) / 1e9;
  const ticks: number[] = [];
  for (let value = Math.floor(min / step) * step; value < max + step; value += step) {
    ticks.push(round(value));
    if (round(value) >= max) break;
  }
  return ticks;
}

/** 950, 1,284, 12.9K, 4.2M: compact past 10,000, as axis ticks and stat tiles show numbers. */
export function compactNumber(value: number): string {
  if (Math.abs(value) < 10_000) {
    return value.toLocaleString('en-US');
  }
  return new Intl.NumberFormat('en-US', { notation: 'compact', maximumFractionDigits: 1 }).format(
    value,
  );
}

/**
 * The width of the host element in CSS pixels, following resizes. `fallback` until the first
 * render (and where ResizeObserver is missing, as in tests). Call from an injection context.
 */
export function hostWidth(fallback: number): Signal<number> {
  const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  const destroyRef = inject(DestroyRef);
  const width = signal(fallback);
  afterNextRender(() => {
    if (host.clientWidth > 0) width.set(host.clientWidth);
    if (typeof ResizeObserver === 'undefined') return;
    const observer = new ResizeObserver(([entry]) => {
      const next = Math.round(entry.contentRect.width);
      if (next > 0) width.set(next);
    });
    observer.observe(host);
    destroyRef.onDestroy(() => observer.disconnect());
  });
  return width.asReadonly();
}

/** Path of a column with rounded top corners and a square foot on the baseline. */
export function columnPath(
  x: number,
  y: number,
  width: number,
  height: number,
  radius = 4,
): string {
  if (height <= 0 || width <= 0) return '';
  const r = Math.min(radius, height, width / 2);
  const bottom = y + height;
  return (
    `M${x},${bottom}V${y + r}Q${x},${y} ${x + r},${y}` +
    `H${x + width - r}Q${x + width},${y} ${x + width},${y + r}V${bottom}Z`
  );
}

/**
 * The point a chart's keyboard moves to: the arrow keys step from `current` (from either end when
 * nothing is active yet), Home and End jump. Undefined for other keys or an empty chart.
 */
export function keyboardIndex(
  key: string,
  current: number | undefined,
  count: number,
): number | undefined {
  if (count === 0) return undefined;
  const moves: Record<string, number> = {
    ArrowLeft: (current ?? count) - 1,
    ArrowRight: (current ?? -1) + 1,
    Home: 0,
    End: count - 1,
  };
  return key in moves ? Math.min(count - 1, Math.max(0, moves[key])) : undefined;
}
