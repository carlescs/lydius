/** The name of the key that `isSearchKey` goes with: `⌘` on Apple's keyboards, else `Ctrl`. */
export function commandKey(): string {
  return /Mac|iPhone|iPad/.test(navigator.userAgent) ? '⌘' : 'Ctrl';
}

/** Ctrl+K or ⌘K, which works from a field too. */
export function isSearchKey(event: KeyboardEvent): boolean {
  return (
    (event.ctrlKey || event.metaKey) &&
    !event.altKey &&
    !event.shiftKey &&
    event.key.toLowerCase() === 'k'
  );
}

/**
 * Whether a key press is free for a page's single-key shortcut (`/`, `j`, `k`): no modifier, and not
 * typed into a field, a menu or an open dialog.
 */
export function isShortcutKey(event: KeyboardEvent): boolean {
  if (event.defaultPrevented || event.ctrlKey || event.metaKey || event.altKey) return false;
  const target = event.target instanceof HTMLElement ? event.target : null;
  if (!target) return true;
  if (target.isContentEditable) return false;
  if (target.closest('input, textarea, select, [role="dialog"], [role="menu"]')) return false;
  return true;
}
