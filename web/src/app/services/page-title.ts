import { effect, EffectRef, inject } from '@angular/core';
import { Title } from '@angular/platform-browser';

/**
 * Names the browser tab after what the page shows, once it is loaded: `parts` returns the names from
 * the most to the least specific (a finding's rule, its project), or null while loading, which keeps
 * the route's own title. Tabs, history and screen readers can then tell two analyses apart. Call it
 * from an injection context (a component's constructor or field initializer).
 */
export function pageTitle(parts: () => readonly (string | null | undefined)[] | null): EffectRef {
  const title = inject(Title);
  return effect(() => {
    const names = parts()?.filter((part): part is string => !!part);
    if (names?.length) {
      title.setTitle([...names, 'Lydius'].join(' · '));
    }
  });
}
