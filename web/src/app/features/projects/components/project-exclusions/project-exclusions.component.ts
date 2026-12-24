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
import { apiErrorMessage } from '../../../../services/api.service';
import { ToastService } from '../../../../services/toast.service';
import { ProjectDetail } from '../../models/project.model';
import { ProjectsService } from '../../services/projects.service';
import { trackUnsavedChanges } from '../../../../services/unsaved-changes.service';

/** The most patterns per list, as the server enforces it. */
export const MAX_EXCLUSION_PATTERNS = 200;

/** One pattern per line: trimmed, without blanks or repeats (`#` lines stay out too, as comments). */
export function parseExclusions(text: string): string[] {
  const patterns = text
    .split(/\r?\n/)
    .map((line) => line.trim())
    .filter((line) => line.length > 0 && !line.startsWith('#'));
  return [...new Set(patterns)];
}

/** Why the patterns cannot be saved, or null. The server checks them again. */
export function exclusionsError(patterns: readonly string[]): string | null {
  if (patterns.length > MAX_EXCLUSION_PATTERNS) {
    return `At most ${MAX_EXCLUSION_PATTERNS} patterns.`;
  }
  const outside = patterns.find((p) => p.replaceAll('\\', '/').split('/').includes('..'));
  return outside ? `“${outside}” points outside the repository.` : null;
}

function sameList(a: readonly string[], b: readonly string[]): boolean {
  return a.length === b.length && a.every((value, i) => value === b[i]);
}

/**
 * A project's paths left out of the analysis (not scanned; findings in them dropped) and of code
 * coverage only, as globs relative to the repository root, one per line (ADR 0060). The CLI reads
 * them before it scans, and the server applies them again on upload. Admins only.
 */
@Component({
  selector: 'app-project-exclusions',
  templateUrl: './project-exclusions.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectExclusionsComponent {
  private readonly toasts = inject(ToastService);
  private readonly projects = inject(ProjectsService);

  readonly project = input.required<ProjectDetail>();
  /** Saved; the parent reloads the project. */
  readonly saved = output();

  protected readonly analysisText = signal('');
  protected readonly coverageText = signal('');
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly analysis = computed(() => parseExclusions(this.analysisText()));
  protected readonly coverage = computed(() => parseExclusions(this.coverageText()));
  protected readonly analysisError = computed(() => exclusionsError(this.analysis()));
  protected readonly coverageError = computed(() => exclusionsError(this.coverage()));
  protected readonly valid = computed(() => !this.analysisError() && !this.coverageError());
  protected readonly dirty = computed(() => {
    const current = this.project();
    return (
      !sameList(this.analysis(), current.analysisExclusions ?? []) ||
      !sameList(this.coverage(), current.coverageExclusions ?? [])
    );
  });

  constructor() {
    trackUnsavedChanges(this.dirty);
    effect(() => this.reset(this.project()));
  }

  protected discard(): void {
    this.reset(this.project());
  }

  protected async save(): Promise<void> {
    if (!this.valid() || !this.dirty()) {
      return;
    }

    this.busy.set(true);
    this.error.set(null);
    try {
      await this.projects.update(this.project().id, {
        analysisExclusions: this.analysis(),
        coverageExclusions: this.coverage(),
      });
      this.toasts.show('Exclusions saved. They apply from the next scan.');
      this.saved.emit();
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'Could not save the exclusions.'));
    } finally {
      this.busy.set(false);
    }
  }

  private reset(project: ProjectDetail): void {
    this.analysisText.set((project.analysisExclusions ?? []).join('\n'));
    this.coverageText.set((project.coverageExclusions ?? []).join('\n'));
    this.error.set(null);
  }
}
