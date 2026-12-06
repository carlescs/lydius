import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { apiErrorMessage } from '../../../../services/api.service';
import { groupRules, RuleGroup } from '../../../rules/models/rule.model';
import { RulesService } from '../../../rules/services/rules.service';
import {
  MAX_CYCLOMATIC_COMPLEXITY,
  MIN_CYCLOMATIC_COMPLEXITY,
  ProjectDetail,
} from '../../models/project.model';
import { ProjectsService } from '../../services/projects.service';

/**
 * Which rules run on a project: one checkbox per rule, and the maximum cyclomatic complexity of a method,
 * saved together. Admins only.
 */
@Component({
  selector: 'app-project-rules',
  imports: [SeverityBadgeComponent],
  templateUrl: './project-rules.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectRulesComponent {
  private readonly projects = inject(ProjectsService);

  readonly project = input.required<ProjectDetail>();
  /** The selection was saved; the page reloads the project. */
  readonly saved = output();

  protected readonly rules = inject(RulesService).rules();
  protected readonly groups = computed(() => groupRules(this.rules.value()));

  /** Ids of the rules turned off, as edited (not saved yet). */
  protected readonly disabled = signal<ReadonlySet<string>>(new Set());
  /** The maximum cyclomatic complexity, as edited (NaN while the field is empty). */
  protected readonly maxComplexity = signal<number>(Number.NaN);
  protected readonly minComplexity = MIN_CYCLOMATIC_COMPLEXITY;
  protected readonly maxComplexityLimit = MAX_CYCLOMATIC_COMPLEXITY;
  protected readonly complexityValid = computed(() => {
    const value = this.maxComplexity();
    return (
      Number.isInteger(value) &&
      value >= MIN_CYCLOMATIC_COMPLEXITY &&
      value <= MAX_CYCLOMATIC_COMPLEXITY
    );
  });
  protected readonly dirty = computed(
    () =>
      !sameIds(this.disabled(), new Set(this.project().disabledRules)) ||
      this.maxComplexity() !== this.project().maxCyclomaticComplexity,
  );
  protected readonly enabledCount = computed(
    () => this.rules.value().filter((rule) => !this.disabled().has(rule.id)).length,
  );

  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);

  constructor() {
    // Follow the project as loaded (again after each save).
    effect(() => {
      this.disabled.set(new Set(this.project().disabledRules));
      this.maxComplexity.set(this.project().maxCyclomaticComplexity);
    });
  }

  protected setMaxComplexity(value: number): void {
    this.maxComplexity.set(value);
    this.notice.set(null);
  }

  protected isEnabled(id: string): boolean {
    return !this.disabled().has(id);
  }

  protected enabledIn(group: RuleGroup): number {
    return group.rules.filter((rule) => this.isEnabled(rule.id)).length;
  }

  protected toggle(id: string, enabled: boolean): void {
    this.setRules([id], enabled);
  }

  /** Turns every rule of the group on or off. */
  protected setGroup(group: RuleGroup, enabled: boolean): void {
    this.setRules(
      group.rules.map((rule) => rule.id),
      enabled,
    );
  }

  protected reset(): void {
    this.disabled.set(new Set(this.project().disabledRules));
    this.maxComplexity.set(this.project().maxCyclomaticComplexity);
    this.notice.set(null);
    this.error.set(null);
  }

  protected async save(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    this.notice.set(null);
    try {
      const disabledRules = [...this.disabled()].sort((a, b) => a.localeCompare(b));
      await this.projects.update(this.project().id, {
        disabledRules,
        maxCyclomaticComplexity: this.maxComplexity(),
      });
      this.notice.set('Rules saved. They apply from the next scan.');
      this.saved.emit();
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'The rules could not be saved.'));
    } finally {
      this.busy.set(false);
    }
  }

  private setRules(ids: readonly string[], enabled: boolean): void {
    const next = new Set(this.disabled());
    for (const id of ids) {
      if (enabled) {
        next.delete(id);
      } else {
        next.add(id);
      }
    }
    this.disabled.set(next);
    this.notice.set(null);
  }
}

function sameIds(a: ReadonlySet<string>, b: ReadonlySet<string>): boolean {
  return a.size === b.size && [...a].every((id) => b.has(id));
}
