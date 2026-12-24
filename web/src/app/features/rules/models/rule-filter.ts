import { ActiveFilter } from '../../../components/list-toolbar/list-toolbar.model';
import { SEVERITIES, Severity } from '../../../models/analysis.model';
import { RULE_STATES, RuleDefinition, RuleState } from './rule.model';

/** What a rule's findings are, with the names the rest of the dashboard uses. */
export type RuleType = 'code' | 'smells' | 'hotspots' | 'advisories';

export const RULE_TYPES: readonly { readonly value: RuleType; readonly label: string }[] = [
  { value: 'code', label: 'Code issues' },
  { value: 'smells', label: 'Code smells' },
  { value: 'hotspots', label: 'Security hotspots' },
  { value: 'advisories', label: 'Advisories' },
];

/** The filters of a list of rules, kept in the query string under the same names (ADR 0006, 0085). */
export interface RuleFilter {
  readonly q?: string;
  /** Plugin id: the rules' language. */
  readonly plugin?: string;
  readonly type?: RuleType;
  readonly status?: RuleState;
  readonly severity?: Severity;
  /** Only rules set up differently from their default. */
  readonly changed?: boolean;
}

/** Query parameters that empty every filter. */
export const NO_RULE_FILTER: Readonly<Record<keyof RuleFilter, null>> = {
  q: null,
  plugin: null,
  type: null,
  status: null,
  severity: null,
  changed: null,
};

export function ruleType(rule: RuleDefinition): RuleType {
  if (rule.kind === 'Sca') return 'advisories';
  if (rule.isSecurityHotspot) return 'hotspots';
  return rule.isCodeSmell ? 'smells' : 'code';
}

/** Reads a filter from query parameters, leaving out values it does not know. */
export function toRuleFilter(params: Readonly<Record<keyof RuleFilter, unknown>>): RuleFilter {
  const text = (value: unknown) => (typeof value === 'string' && value.trim()) || undefined;
  return {
    q: text(params.q),
    plugin: text(params.plugin),
    type: RULE_TYPES.find((t) => t.value === params.type)?.value,
    status: RULE_STATES.find((s) => s === params.status),
    severity: SEVERITIES.find((s) => s === params.severity),
    changed: params.changed === 'true' || params.changed === true || undefined,
  };
}

/** What the filters compare that depends on whose settings are shown: the server's or a project's. */
export interface RuleSetup {
  readonly state: (rule: RuleDefinition) => RuleState;
  readonly severity: (rule: RuleDefinition) => Severity | null;
  readonly changed: (rule: RuleDefinition) => boolean;
}

export function filterRules(
  rules: readonly RuleDefinition[],
  filter: RuleFilter,
  setup: RuleSetup,
): RuleDefinition[] {
  const search = filter.q?.toLowerCase();
  return rules.filter(
    (rule) =>
      (!filter.plugin || rule.pluginId === filter.plugin) &&
      (!filter.type || ruleType(rule) === filter.type) &&
      (!filter.status || setup.state(rule) === filter.status) &&
      (!filter.severity || setup.severity(rule) === filter.severity) &&
      (!filter.changed || setup.changed(rule)) &&
      (!search ||
        `${rule.name} ${rule.id} ${rule.description} ${rule.group ?? ''}`
          .toLowerCase()
          .includes(search)),
  );
}

/** The filters that are set, for the toolbar's chips. */
export function ruleFilterChips(
  filter: RuleFilter,
  plugins: readonly { readonly value: string; readonly label: string }[],
): ActiveFilter[] {
  const labels: Readonly<Record<keyof RuleFilter, string | undefined>> = {
    q: filter.q && `“${filter.q}”`,
    plugin:
      filter.plugin && (plugins.find((p) => p.value === filter.plugin)?.label ?? filter.plugin),
    type: RULE_TYPES.find((t) => t.value === filter.type)?.label,
    status: filter.status,
    severity: filter.severity,
    changed: filter.changed ? 'Changed' : undefined,
  };
  return Object.entries(labels).flatMap(([key, label]) => (label ? [{ key, label }] : []));
}
