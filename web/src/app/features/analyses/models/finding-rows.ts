import { FindingItem, FindingRepeat } from './finding.model';

/**
 * A row of a findings table: a finding, or the header of one issue in several places (ADR 0072), which folds the
 * findings of the repeat (its places) under it.
 */
export type FindingRow =
  | {
      readonly kind: 'finding';
      readonly finding: FindingItem;
      /** Its index in the loaded findings, for the finding page's previous and next links. */
      readonly index: number;
      /** True for a place of a repeated issue, under its header. */
      readonly nested: boolean;
    }
  | {
      readonly kind: 'repeat';
      /** Opens and folds the repeat; unique in the table. */
      readonly openKey: string;
      readonly repeat: FindingRepeat;
      /** Its first finding, which gives the rule, severity and message. */
      readonly finding: FindingItem;
      readonly open: boolean;
    };

/**
 * The rows of loaded findings: each run of findings of one repeat gets a header, and its findings show only while
 * it is open. `scope` keeps keys apart between groups of a grouped list.
 */
export function findingRows(
  findings: readonly FindingItem[],
  isOpen: (openKey: string) => boolean,
  scope = '',
): FindingRow[] {
  const rows: FindingRow[] = [];
  let open = false;
  findings.forEach((finding, index) => {
    const repeat = finding.repeat;
    if (repeat && findings[index - 1]?.repeat?.key !== repeat.key) {
      const openKey = `${scope}|${repeat.key}`;
      open = isOpen(openKey);
      rows.push({ kind: 'repeat', openKey, repeat, finding, open });
    }
    if (!repeat) {
      rows.push({ kind: 'finding', finding, index, nested: false });
    } else if (open) {
      rows.push({ kind: 'finding', finding, index, nested: true });
    }
  });
  return rows;
}

export const trackFindingRow = (_: number, row: FindingRow): string =>
  row.kind === 'repeat' ? row.openKey : `f${row.finding.id}`;
