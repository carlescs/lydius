/**
 * Removes a branch whose name matches `pattern` once it has had no analysis for `days` days (ADR 0060).
 * `*` matches any run of characters (`/` included), `?` one character. `days: 0` keeps matching
 * branches, so a rule can exempt them from later, broader rules. The first matching rule applies,
 * and a project's main branch is never removed.
 */
export interface BranchRetentionRule {
  readonly pattern: string;
  readonly days: number;
}

/** Limits, as the server enforces them (`BranchRetention` in the API). */
export const MAX_BRANCH_RETENTION_RULES = 50;
export const MAX_BRANCH_RETENTION_PATTERN_LENGTH = 255;
export const MIN_BRANCH_RETENTION_DAYS = 0;
export const MAX_BRANCH_RETENTION_DAYS = 3650;

/** A message for the first problem in `rules`, or null when the server would accept them. */
export function validateBranchRetentionRules(rules: readonly BranchRetentionRule[]): string | null {
  if (rules.length > MAX_BRANCH_RETENTION_RULES) {
    return `At most ${MAX_BRANCH_RETENTION_RULES} rules.`;
  }
  const seen = new Set<string>();
  for (const [index, rule] of rules.entries()) {
    const pattern = rule.pattern.trim();
    if (pattern.length === 0 || pattern.length > MAX_BRANCH_RETENTION_PATTERN_LENGTH) {
      return `Rule ${index + 1}: enter a branch pattern.`;
    }
    if (seen.has(pattern)) {
      return `Rule ${index + 1}: “${pattern}” is already used by an earlier rule.`;
    }
    seen.add(pattern);
    if (
      !Number.isInteger(rule.days) ||
      rule.days < MIN_BRANCH_RETENTION_DAYS ||
      rule.days > MAX_BRANCH_RETENTION_DAYS
    ) {
      return `Rule ${index + 1}: days must be a whole number between ${MIN_BRANCH_RETENTION_DAYS} and ${MAX_BRANCH_RETENTION_DAYS}.`;
    }
  }
  return null;
}

/** Whether `branch` matches the glob `pattern` (`*` any run of characters, `?` one character). */
export function matchesBranchPattern(pattern: string, branch: string): boolean {
  let p = 0;
  let b = 0;
  let star = -1;
  let resume = 0;
  while (b < branch.length) {
    if (p < pattern.length && (pattern[p] === '?' || pattern[p] === branch[b])) {
      p++;
      b++;
    } else if (p < pattern.length && pattern[p] === '*') {
      star = p++;
      resume = b;
    } else if (star >= 0) {
      p = star + 1;
      b = ++resume;
    } else {
      return false;
    }
  }
  while (p < pattern.length && pattern[p] === '*') {
    p++;
  }
  return p === pattern.length;
}

/** The rule that applies to `branch` (the first that matches), or undefined. */
export function branchRetentionRuleFor(
  rules: readonly BranchRetentionRule[],
  branch: string,
): BranchRetentionRule | undefined {
  return rules.find((rule) => matchesBranchPattern(rule.pattern.trim(), branch));
}

export function sameBranchRetentionRules(
  a: readonly BranchRetentionRule[],
  b: readonly BranchRetentionRule[],
): boolean {
  return (
    a.length === b.length &&
    a.every((rule, i) => rule.pattern.trim() === b[i].pattern.trim() && rule.days === b[i].days)
  );
}

/** One line per rule, e.g. “claude/* — removed after 7 days without an analysis”. */
export function describeBranchRetentionRule(rule: BranchRetentionRule): string {
  return rule.days === 0
    ? `${rule.pattern} — kept`
    : `${rule.pattern} — removed after ${rule.days} day${rule.days === 1 ? '' : 's'} without an analysis`;
}
