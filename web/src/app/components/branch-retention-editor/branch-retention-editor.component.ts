import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import {
  BranchRetentionRule,
  branchRetentionRuleFor,
  MAX_BRANCH_RETENTION_DAYS,
  MAX_BRANCH_RETENTION_RULES,
  MIN_BRANCH_RETENTION_DAYS,
  validateBranchRetentionRules,
} from '../../models/branch-retention.model';
import { IconComponent } from '../icon/icon.component';

/**
 * Edits an ordered list of {@link BranchRetentionRule}s (ADR 0060): a branch pattern and the days
 * without an analysis before a matching branch is removed. The first matching rule applies, so
 * rules can be moved up and down; a field tries a branch name against the rules.
 */
@Component({
  selector: 'app-branch-retention-editor',
  imports: [IconComponent],
  templateUrl: './branch-retention-editor.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BranchRetentionEditorComponent {
  readonly rules = input.required<readonly BranchRetentionRule[]>();
  readonly disabled = input(false);
  /** The project's main branch, which is never removed; leave out on server-wide settings. */
  readonly mainBranch = input<string | null>(null);
  readonly rulesChange = output<readonly BranchRetentionRule[]>();

  protected readonly minDays = MIN_BRANCH_RETENTION_DAYS;
  protected readonly maxDays = MAX_BRANCH_RETENTION_DAYS;

  protected readonly validationError = computed(() => validateBranchRetentionRules(this.rules()));
  protected readonly canAdd = computed(
    () => !this.disabled() && this.rules().length < MAX_BRANCH_RETENTION_RULES,
  );

  protected readonly tryBranch = signal('');
  protected readonly tryResult = computed(() => {
    const branch = this.tryBranch().trim();
    if (!branch) {
      return null;
    }
    if (branch === this.mainBranch()) {
      return 'The main branch is never removed.';
    }
    const rules = this.rules();
    const rule = branchRetentionRuleFor(rules, branch);
    if (!rule) {
      return 'No rule matches: the branch is kept.';
    }
    const position = rules.indexOf(rule) + 1;
    return rule.days === 0
      ? `Rule ${position} (${rule.pattern.trim()}) keeps it.`
      : `Rule ${position} (${rule.pattern.trim()}) removes it after ${rule.days} day${rule.days === 1 ? '' : 's'} without an analysis.`;
  });

  protected addRule(): void {
    this.emit([...this.rules(), { pattern: '', days: 30 }]);
  }

  protected removeRule(index: number): void {
    this.emit(this.rules().filter((_, i) => i !== index));
  }

  protected moveRule(index: number, offset: -1 | 1): void {
    const target = index + offset;
    const rules = [...this.rules()];
    if (target < 0 || target >= rules.length) {
      return;
    }
    [rules[index], rules[target]] = [rules[target], rules[index]];
    this.emit(rules);
  }

  protected setPattern(index: number, pattern: string): void {
    this.emit(this.rules().map((rule, i) => (i === index ? { ...rule, pattern } : rule)));
  }

  protected setDays(index: number, raw: string): void {
    const days = raw.trim() === '' ? Number.NaN : Number(raw);
    this.emit(this.rules().map((rule, i) => (i === index ? { ...rule, days } : rule)));
  }

  protected daysValue(rule: BranchRetentionRule): string {
    return Number.isNaN(rule.days) ? '' : String(rule.days);
  }

  private emit(rules: readonly BranchRetentionRule[]): void {
    this.rulesChange.emit(rules);
  }
}
