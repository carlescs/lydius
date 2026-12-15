import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiService, apiErrorMessage } from '../../../../services/api.service';
import { ProjectDetail } from '../../../projects/models/project.model';
import { ProjectsService } from '../../../projects/services/projects.service';
import { ExcludableFolder, excludableFolders } from '../../models/excludable-folders';
import { FindingKind, FindingsPage } from '../../models/finding.model';

/** What the dialog needs: the project to change, and the analysis list it was opened from. */
export interface ExcludePathsDialogData {
  readonly projectId: string;
  readonly analysisId: string;
  readonly kinds: readonly FindingKind[];
}

/**
 * Leaves folders out of a project's analysis (ADR 0060) from an analysis page: it offers the folders holding most of
 * the list's findings, such as vendored code, and adds the chosen ones to the project's analysis exclusions. They apply
 * from the next scan. Closes with the patterns added. Admins only.
 */
@Component({
  selector: 'app-exclude-paths-dialog',
  templateUrl: './exclude-paths-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'dialog-panel' },
})
export class ExcludePathsDialogComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly projects = inject(ProjectsService);
  protected readonly ref = inject<DialogRef<readonly string[]>>(DialogRef);
  protected readonly data = inject<ExcludePathsDialogData>(DIALOG_DATA);

  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly folders = signal<readonly ExcludableFolder[]>([]);
  protected readonly selected = signal<ReadonlySet<string>>(new Set());
  private existing: readonly string[] = [];

  /** Findings in the chosen folders; a folder inside another chosen one adds none. */
  protected readonly selectedCount = computed(() => {
    const chosen = this.folders().filter((f) => this.selected().has(f.pattern));
    return chosen
      .filter((f) => !chosen.some((o) => o !== f && f.pattern.startsWith(o.pattern)))
      .reduce((sum, f) => sum + f.count, 0);
  });

  async ngOnInit(): Promise<void> {
    try {
      const kinds = this.data.kinds.map((k) => `kind=${encodeURIComponent(k)}`).join('&');
      const [project, files] = await Promise.all([
        firstValueFrom(
          this.api.get<ProjectDetail>(`/projects/${encodeURIComponent(this.data.projectId)}`),
        ),
        firstValueFrom(
          this.api.get<FindingsPage>(
            `/analyses/${encodeURIComponent(this.data.analysisId)}/findings?groupBy=file&dismissed=false&${kinds}`,
          ),
        ),
      ]);
      this.existing = project.analysisExclusions ?? [];
      this.folders.set(
        excludableFolders(
          (files.groups ?? []).map((g) => ({ path: g.key, count: g.count })),
          this.existing,
        ),
      );
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'Could not load the folders of these findings.'));
    } finally {
      this.loading.set(false);
    }
  }

  protected toggle(pattern: string, checked: boolean): void {
    this.selected.update((current) => {
      const next = new Set(current);
      if (checked) next.add(pattern);
      else next.delete(pattern);
      return next;
    });
  }

  protected async save(): Promise<void> {
    const added = this.folders()
      .map((f) => f.pattern)
      .filter((p) => this.selected().has(p));
    if (added.length === 0) return;

    this.saving.set(true);
    this.error.set(null);
    try {
      await this.projects.update(this.data.projectId, {
        analysisExclusions: [...this.existing, ...added],
      });
      this.ref.close(added);
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'Could not save the exclusions.'));
    } finally {
      this.saving.set(false);
    }
  }
}
