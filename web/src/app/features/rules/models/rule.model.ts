import { Severity } from '../../../models/analysis.model';

/** The family of analyzer a rule belongs to. */
export type RuleKind = 'Sast' | 'Secret' | 'Sca';

/** A rule as listed by `GET /api/rules`. Projects turn rules off by id (ADR 0019). */
export interface RuleDefinition {
  readonly id: string;
  readonly kind: RuleKind;
  readonly name: string;
  readonly description: string;
  /** Default severity; null for dependency advisories, which each carry their own. */
  readonly severity: Severity | null;
  readonly helpUri: string | null;
}

/** Rules of one kind, in catalog order. */
export interface RuleGroup {
  readonly kind: RuleKind;
  readonly label: string;
  readonly rules: readonly RuleDefinition[];
}

const KIND_LABELS: Record<RuleKind, string> = {
  Sast: 'Code (C#)',
  Secret: 'Secrets',
  Sca: 'Dependencies',
};

const KIND_ORDER: readonly RuleKind[] = ['Sast', 'Secret', 'Sca'];

/** Groups rules by kind: code, secrets, then dependencies. Empty groups are left out. */
export function groupRules(rules: readonly RuleDefinition[]): RuleGroup[] {
  return KIND_ORDER.map((kind) => ({
    kind,
    label: KIND_LABELS[kind],
    rules: rules.filter((rule) => rule.kind === kind),
  })).filter((group) => group.rules.length > 0);
}
