import {
  branchRetentionRuleFor,
  matchesBranchPattern,
  validateBranchRetentionRules,
} from './branch-retention.model';

describe('branch retention rules', () => {
  it('matches globs like the server', () => {
    expect(matchesBranchPattern('claude/*', 'claude/a/b')).toBe(true);
    expect(matchesBranchPattern('claude/*', 'claude')).toBe(false);
    expect(matchesBranchPattern('qa', 'qa')).toBe(true);
    expect(matchesBranchPattern('qa', 'QA')).toBe(false);
    expect(matchesBranchPattern('release-?', 'release-1')).toBe(true);
    expect(matchesBranchPattern('release-?', 'release-10')).toBe(false);
    expect(matchesBranchPattern('a*b*c', 'axxbyyc')).toBe(true);
  });

  it('applies the first matching rule', () => {
    const rules = [
      { pattern: 'feature/keep-*', days: 0 },
      { pattern: 'feature/*', days: 14 },
    ];
    expect(branchRetentionRuleFor(rules, 'feature/keep-me')?.days).toBe(0);
    expect(branchRetentionRuleFor(rules, 'feature/x')?.days).toBe(14);
    expect(branchRetentionRuleFor(rules, 'main')).toBeUndefined();
  });

  it('validates patterns, days and duplicates', () => {
    expect(validateBranchRetentionRules([{ pattern: 'qa', days: 90 }])).toBeNull();
    expect(validateBranchRetentionRules([{ pattern: ' ', days: 1 }])).toContain('pattern');
    expect(validateBranchRetentionRules([{ pattern: 'qa', days: 3651 }])).toContain('days');
    expect(validateBranchRetentionRules([{ pattern: 'qa', days: Number.NaN }])).toContain('days');
    expect(
      validateBranchRetentionRules([
        { pattern: 'qa', days: 1 },
        { pattern: 'qa ', days: 2 },
      ]),
    ).toContain('already used');
  });
});
