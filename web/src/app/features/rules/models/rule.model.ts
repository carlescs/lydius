import { Severity } from '../../../models/analysis.model';

/** The family of analyzer a rule belongs to. */
export type RuleKind = 'Sast' | 'Secret' | 'Sca';

/** The kind of value a rule parameter takes; the form control is built from it (ADR 0040). */
export type RuleParameterType = 'Integer' | 'Number' | 'Boolean' | 'String' | 'Choice';

export type RuleParameterValue = number | boolean | string;

/** A setting a plugin declares for one of its rules; each project may change it. */
export interface RuleParameterDefinition {
  /** Key of the value in `RuleSettings`. */
  readonly name: string;
  readonly type: RuleParameterType;
  readonly label: string;
  readonly description: string;
  /** Value of a project that never set one. */
  readonly default: RuleParameterValue | null;
  readonly minimum: number | null;
  readonly maximum: number | null;
  /** Values a `Choice` parameter accepts. */
  readonly options: readonly string[] | null;
}

/**
 * A rule as listed by `GET /api/rules`. Rules come from plugins, which describe them (ADR 0040);
 * the server and each project turn rules on or off by id (ADR 0069) and set their parameters.
 */
export interface RuleDefinition {
  readonly id: string;
  readonly kind: RuleKind;
  readonly name: string;
  readonly description: string;
  /** Default severity; null for dependency advisories, which each carry their own. */
  readonly severity: Severity | null;
  readonly helpUri: string | null;
  /** The plugin the rule comes from; null for the built-in dependency advisories. */
  readonly pluginId: string | null;
  readonly pluginName: string | null;
  /** The group the rule belongs to within its plugin (ADR 0051); null when it has none. */
  readonly group: string | null;
  readonly parameters: readonly RuleParameterDefinition[];
  /**
   * Whether the rule runs where neither the server nor the project chose (ADR 0069). Missing from older
   * servers (on).
   */
  readonly enabledByDefault?: boolean;
  /** Whether findings of this rule are security hotspots rather than code issues. */
  readonly isSecurityHotspot?: boolean;
  /** Whether findings of this rule are code smells rather than bugs or vulnerabilities. */
  readonly isCodeSmell?: boolean;
}

/** Whether a rule runs (ADR 0069). */
export type RuleState = 'Enabled' | 'Disabled';

export const RULE_STATES: readonly RuleState[] = ['Enabled', 'Disabled'];

/**
 * Rules turned on or off: rule id → state (ADR 0069). The server keeps one map for every project and one
 * per project, which wins; a rule in neither follows `enabledByDefault`.
 */
export type RuleStates = Readonly<Record<string, RuleState>>;

/** The state a rule has without any choice: its plugin's default. */
export function defaultState(rule: RuleDefinition): RuleState {
  return rule.enabledByDefault === false ? 'Disabled' : 'Enabled';
}

/** The state a rule gets: the project's, else the server's, else its own. */
export function effectiveState(
  rule: RuleDefinition,
  serverStates: RuleStates | undefined,
  projectStates?: RuleStates,
): RuleState {
  return projectStates?.[rule.id] ?? serverStates?.[rule.id] ?? defaultState(rule);
}

/** Whether two state maps hold the same states (ignoring key order). */
export function sameStates(a: RuleStates, b: RuleStates): boolean {
  const keys = Object.keys(a);
  return keys.length === Object.keys(b).length && keys.every((key) => a[key] === b[key]);
}

/** `states` with `ruleId` set to `state`, or left out when `state` is null. */
export function withState(states: RuleStates, ruleId: string, state: RuleState | null): RuleStates {
  const next: Record<string, RuleState> = { ...states };
  if (state === null) {
    delete next[ruleId];
  } else {
    next[ruleId] = state;
  }
  return next;
}

/** A project's parameter values: rule id → parameter name → value. Missing values take the default. */
export type RuleSettings = Readonly<Record<string, Readonly<Record<string, RuleParameterValue>>>>;

/**
 * Severities given to rules in place of their own: rule id → severity (ADR 0048). The server keeps one map for
 * every project and one per project, which wins; dependency advisories keep each advisory's severity.
 */
export type SeverityOverrides = Readonly<Record<string, Severity>>;

/** Whether two override maps hold the same severities (ignoring key order). */
export function sameOverrides(a: SeverityOverrides, b: SeverityOverrides): boolean {
  const keys = Object.keys(a);
  return keys.length === Object.keys(b).length && keys.every((key) => a[key] === b[key]);
}

/** The keys whose values differ between two maps, such as the rules an edit changed. */
export function changedKeys<T>(
  a: Readonly<Record<string, T>>,
  b: Readonly<Record<string, T>>,
  same: (x: T | undefined, y: T | undefined) => boolean = Object.is,
): string[] {
  return [...new Set([...Object.keys(a), ...Object.keys(b)])].filter(
    (key) => !same(a[key], b[key]),
  );
}

/** "3 rules changed" for the save bar; empty when none is. */
export function changedRulesText(ruleIds: ReadonlySet<string>): string {
  if (ruleIds.size === 0) return '';
  return `${ruleIds.size} ${ruleIds.size === 1 ? 'rule' : 'rules'} changed, not saved`;
}

/** `overrides` with `ruleId` set to `severity`, or left out when `severity` is null. */
export function withOverride(
  overrides: SeverityOverrides,
  ruleId: string,
  severity: Severity | null,
): SeverityOverrides {
  const next: Record<string, Severity> = { ...overrides };
  if (severity === null) {
    delete next[ruleId];
  } else {
    next[ruleId] = severity;
  }
  return next;
}

/** Rules of one group within a plugin. */
export interface RuleSection {
  /** The group's name; null for a plugin's rules without a group. */
  readonly label: string | null;
  readonly rules: readonly RuleDefinition[];
}

/** Rules of one plugin (or the built-in dependency advisories), in the server's order. */
export interface RuleGroup {
  /** The plugin id, or `builtin` for the dependency advisories. */
  readonly key: string;
  readonly label: string;
  /** Every rule of the plugin, section by section. */
  readonly rules: readonly RuleDefinition[];
  /**
   * The plugin's rules by group (ADR 0051): groups in alphabetical order, then the rules without one. A plugin whose
   * rules have no groups has a single section with a null label.
   */
  readonly sections: readonly RuleSection[];
}

const BUILT_IN = 'builtin';

/**
 * Groups rules by plugin, in the order the server lists them (the built-in dependency advisories last), and the
 * rules of each plugin by their group.
 */
export function groupRules(rules: readonly RuleDefinition[]): RuleGroup[] {
  const groups = new Map<string, { label: string; rules: RuleDefinition[] }>();
  for (const rule of rules) {
    const key = rule.pluginId ?? BUILT_IN;
    const group = groups.get(key) ?? { label: rule.pluginName ?? 'Dependencies', rules: [] };
    group.rules.push(rule);
    groups.set(key, group);
  }
  const ordered = [...groups.entries()].sort(
    ([a], [b]) => Number(a === BUILT_IN) - Number(b === BUILT_IN),
  );
  return ordered.map(([key, group]) => {
    const sections = sectionRules(group.rules);
    return {
      key,
      label: group.label,
      rules: sections.flatMap((section) => section.rules),
      sections,
    };
  });
}

/** A plugin's rules by group: named groups alphabetically, then the rules without one. */
function sectionRules(rules: readonly RuleDefinition[]): RuleSection[] {
  const named = new Map<string, RuleDefinition[]>();
  const other: RuleDefinition[] = [];
  for (const rule of rules) {
    const label = rule.group?.trim();
    if (label) {
      named.set(label, [...(named.get(label) ?? []), rule]);
    } else {
      other.push(rule);
    }
  }
  const sections: RuleSection[] = [...named.entries()]
    .sort(([a], [b]) => a.localeCompare(b))
    .map(([label, members]) => ({ label, rules: members }));
  if (other.length > 0) {
    sections.push({ label: sections.length > 0 ? 'Other' : null, rules: other });
  }
  return sections;
}

/** Why `value` is not valid for `parameter`, or null when it is; the server checks the same. */
export function parameterError(
  parameter: RuleParameterDefinition,
  value: RuleParameterValue | null | undefined,
): string | null {
  switch (parameter.type) {
    case 'Integer':
      return typeof value === 'number' && Number.isInteger(value)
        ? rangeError(parameter, value)
        : 'Enter a whole number.';
    case 'Number':
      return typeof value === 'number' && Number.isFinite(value)
        ? rangeError(parameter, value)
        : 'Enter a number.';
    case 'Boolean':
      return typeof value === 'boolean' ? null : 'Choose on or off.';
    case 'String':
      return typeof value === 'string' ? null : 'Enter a value.';
    case 'Choice':
      return typeof value === 'string' && (parameter.options ?? []).includes(value)
        ? null
        : `Choose one of: ${(parameter.options ?? []).join(', ')}.`;
  }
}

function rangeError(parameter: RuleParameterDefinition, value: number): string | null {
  const { minimum: min, maximum: max } = parameter;
  if ((min !== null && value < min) || (max !== null && value > max)) {
    if (min !== null && max !== null) {
      return `Enter a value from ${min} to ${max}.`;
    }
    return min !== null ? `Enter at least ${min}.` : `Enter at most ${max}.`;
  }
  return null;
}

/** The value in effect for a parameter: the project's, else the default. */
export function parameterValue(
  settings: RuleSettings,
  rule: RuleDefinition,
  parameter: RuleParameterDefinition,
): RuleParameterValue | null {
  return settings[rule.id]?.[parameter.name] ?? parameter.default;
}

/**
 * The settings to save: for every rule shown, the values that differ from the default; settings of rules
 * that are not listed (a plugin that is not loaded) are kept as they were.
 */
export function settingsToSave(
  rules: readonly RuleDefinition[],
  current: RuleSettings,
  edited: RuleSettings,
): RuleSettings {
  const known = new Set(rules.map((rule) => rule.id));
  const result: Record<string, Record<string, RuleParameterValue>> = {};
  for (const [ruleId, values] of Object.entries(current)) {
    if (!known.has(ruleId)) {
      result[ruleId] = { ...values };
    }
  }
  for (const rule of rules) {
    for (const parameter of rule.parameters) {
      const value = edited[rule.id]?.[parameter.name];
      if (value !== undefined && value !== parameter.default) {
        (result[rule.id] ??= {})[parameter.name] = value;
      }
    }
  }
  return result;
}

/** Whether two settings hold the same values (ignoring key order). */
export function sameSettings(a: RuleSettings, b: RuleSettings): boolean {
  const flatten = (settings: RuleSettings) =>
    Object.entries(settings)
      .flatMap(([rule, values]) =>
        Object.entries(values).map(([name, value]) => `${rule}\u0000${name}\u0000${String(value)}`),
      )
      .sort((x, y) => x.localeCompare(y));
  const [left, right] = [flatten(a), flatten(b)];
  return left.length === right.length && left.every((entry, i) => entry === right[i]);
}
