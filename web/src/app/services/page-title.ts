import { effect, EffectRef, inject } from '@angular/core';
import { Title } from '@angular/platform-browser';

/** A loaded value, such as an `httpResource`. */
export interface Loaded<T> {
  hasValue(): boolean;
  value(): T;
}

/**
 * Names the browser tab after what the page shows, once `source` has loaded: `parts` returns the names
 * from the most to the least specific (a finding's rule, its project). While `source` loads, the
 * route's own title stays. Tabs, history and screen readers can then tell two analyses apart. Call it
 * from an injection context (a component's constructor or field initializer).
 */
export function pageTitle<T>(
  source: Loaded<T>,
  parts: (value: NonNullable<T>) => readonly (string | null | undefined)[],
): EffectRef {
  const title = inject(Title);
  return effect(() => {
    const value = source.hasValue() ? source.value() : undefined;
    if (value == null) return;
    const names = parts(value).filter((part): part is string => !!part);
    if (names.length) {
      title.setTitle([...names, 'Lydius'].join(' · '));
    }
  });
}
