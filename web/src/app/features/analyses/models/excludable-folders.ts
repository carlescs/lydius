/** A folder whose findings an admin may leave out of the analysis, with how many findings are in it. */
export interface ExcludableFolder {
  /** Relative to the repository root, ending in `/`: as an exclusion pattern it matches everything under it (ADR 0060). */
  readonly pattern: string;
  readonly count: number;
}

const MAX_DEPTH = 3;

/**
 * The folders that hold most of a list's findings, to offer as exclusions: at most `max`, two findings or more each,
 * leaving out folders already excluded and subfolders that hold no fewer findings than their parent (the parent says it
 * all). Biggest first; for a tie, the shorter path.
 */
export function excludableFolders(
  files: readonly { readonly path: string; readonly count: number }[],
  excluded: readonly string[],
  max = 8,
): ExcludableFolder[] {
  const counts = new Map<string, number>();
  for (const { path, count } of files) {
    const segments = path.replaceAll('\\', '/').split('/').slice(0, -1);
    for (let depth = 1; depth <= Math.min(MAX_DEPTH, segments.length); depth++) {
      const folder = segments.slice(0, depth).join('/') + '/';
      counts.set(folder, (counts.get(folder) ?? 0) + count);
    }
  }

  const covered = (folder: string) =>
    excluded.some((pattern) => {
      const p = pattern.replaceAll('\\', '/').replace(/\*\*$/, '').replace(/\/?$/, '/');
      return folder.toLowerCase().startsWith(p.toLowerCase());
    });
  const parentOf = (folder: string) => {
    const cut = folder.slice(0, -1).lastIndexOf('/');
    return cut < 0 ? null : folder.slice(0, cut + 1);
  };

  return [...counts.entries()]
    .filter(([folder, count]) => count >= 2 && !covered(folder))
    .filter(([folder, count]) => {
      const parent = parentOf(folder);
      return !parent || (counts.get(parent) ?? 0) > count;
    })
    .sort(([a, x], [b, y]) => y - x || a.length - b.length || a.localeCompare(b))
    .slice(0, max)
    .map(([pattern, count]) => ({ pattern, count }));
}
