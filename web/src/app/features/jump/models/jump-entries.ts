import { Params } from '@angular/router';
import { IconName } from '../../../components/icon/icon.component';

/** Somewhere to go. */
export interface JumpEntry {
  readonly label: string;
  readonly icon: IconName;
  readonly link: readonly string[];
  readonly queryParams?: Params | null;
  /** Shown at the end of the row: what kind of place it is, or that the user is there. */
  readonly hint?: string;
}

export interface JumpGroup {
  readonly label: string;
  readonly entries: readonly JumpEntry[];
  /** Matching entries left out to keep the list short. */
  readonly more: number;
}

const wordsOf = (text: string) => text.toLocaleLowerCase().split(/\s+/).filter(Boolean);

/** How well `label` matches: 0 starts with the text, 1 has a word that does, 2 contains every word; null if not. */
function rank(label: string, words: readonly string[]): number | null {
  const text = label.toLocaleLowerCase();
  if (!words.every((w) => text.includes(w))) return null;
  if (words.length === 0 || text.startsWith(words[0])) return 0;
  return text.split(/[\s./_-]+/).some((part) => part.startsWith(words[0])) ? 1 : 2;
}

/** The entries that match `query`, best first and otherwise in their own order, at most `limit`. */
export function jumpGroup(
  label: string,
  entries: readonly JumpEntry[],
  query: string,
  limit = Infinity,
): JumpGroup {
  const words = wordsOf(query);
  const matches = entries
    .map((entry) => ({ entry, rank: rank(entry.label, words) }))
    .filter((m): m is { entry: JumpEntry; rank: number } => m.rank !== null)
    .sort((a, b) => a.rank - b.rank)
    .map((m) => m.entry);
  return { label, entries: matches.slice(0, limit), more: Math.max(0, matches.length - limit) };
}
