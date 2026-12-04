/** A user's colour theme (`User.Theme` in the API): follow the device, or always light or dark. */
export type Theme = 'system' | 'light' | 'dark';

/** The themes in the order the account page offers them. */
export const THEMES = [
  { value: 'system', label: 'System', icon: 'monitor' },
  { value: 'light', label: 'Light', icon: 'sun' },
  { value: 'dark', label: 'Dark', icon: 'moon' },
] as const satisfies readonly { value: Theme; label: string; icon: string }[];

export function isTheme(value: unknown): value is Theme {
  return value === 'system' || value === 'light' || value === 'dark';
}
