import { SEVERITIES, Severity } from '../../../models/analysis.model';
import { FindingGroupBy, FindingItem } from './finding.model';

/** Lists up to this many rows stay flat when the grouping is left to the page (ADR 0058). */
export const AUTO_GROUP_MIN_ROWS = 15;
/** From this many groups on, groups start collapsed. */
export const COLLAPSE_FROM_GROUPS = 6;

/** The grouping a list shows: `auto` is flat for short lists and rule groups for long ones. */
export const effectiveGroupBy = (groupBy: FindingGroupBy, rows: number): FindingGroupBy =>
  groupBy === 'auto' ? (rows > AUTO_GROUP_MIN_ROWS ? 'ruleGroup' : 'none') : groupBy;

export interface FindingGroup {
  readonly key: string;
  readonly label: string;
  readonly findings: readonly FindingItem[];
  readonly worst: Severity;
  readonly newCount: number;
}

const rank = (s: Severity): number => SEVERITIES.length - SEVERITIES.indexOf(s);

const keyOf = (f: FindingItem, groupBy: FindingGroupBy): string => {
  switch (groupBy) {
    case 'ruleGroup':
      return f.ruleGroup || 'Other';
    case 'rule':
      return f.ruleId;
    case 'file':
      return f.filePath || '(no file)';
    default:
      return f.severity;
  }
};

/**
 * Arranges findings into one level of groups. Each group keeps the findings' order; groups go worst severity
 * first, then the most findings, then by name, so the order is stable and the worst comes first. Only the
 * 'Other' group goes last in rule groups. Severity groups follow the severity scale.
 */
export const groupFindings = (
  findings: readonly FindingItem[],
  groupBy: FindingGroupBy,
): readonly FindingGroup[] => {
  const map = new Map<string, FindingItem[]>();
  for (const f of findings) {
    const key = keyOf(f, groupBy);
    const list = map.get(key);
    if (list) list.push(f);
    else map.set(key, [f]);
  }

  const groups = [...map.entries()].map(([key, items]) => ({
    key,
    label: key,
    findings: items,
    worst: items.reduce((w, f) => (rank(f.severity) > rank(w) ? f.severity : w), items[0].severity),
    newCount: items.filter((f) => f.isNew).length,
  }));

  return groups.sort((a, b) => {
    if (groupBy === 'ruleGroup' && (a.key === 'Other') !== (b.key === 'Other')) {
      return a.key === 'Other' ? 1 : -1;
    }
    return (
      rank(b.worst) - rank(a.worst) ||
      b.findings.length - a.findings.length ||
      a.key.localeCompare(b.key)
    );
  });
};
