import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ListToolbarComponent } from '../../../../components/list-toolbar/list-toolbar.component';
import {
  ActiveFilter,
  ToolbarOption,
} from '../../../../components/list-toolbar/list-toolbar.model';
import { GateStatus } from '../../../../models/analysis.model';
import { GateBadgeComponent } from '../../../../components/gate-badge/gate-badge.component';
import { IconComponent } from '../../../../components/icon/icon.component';
import { MergeRequestSummary } from '../../models/project.model';
import { ProjectsService } from '../../services/projects.service';
import { ProjectHeaderComponent } from '../project-header/project-header.component';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { ProjectLoadErrorComponent } from '../project-load-error/project-load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { pageTitle } from '../../../../services/page-title';
import { WhenPipe } from '../../../../pipes/when.pipe';
import { CodeHostPipe } from '../../../../pipes/code-host.pipe';

/**
 * `/projects/:projectId/merge-requests?all=true&q=…&gate=Failed&order=new`: lists the merge/pull requests analyzed
 * for a project, filtered to the project's active day window unless `all` is true. Search, gate and order work on
 * the loaded list and live in the query string like every list's toolbar (ADR 0058).
 */
@Component({
  selector: 'app-merge-requests-page',
  imports: [
    CodeHostPipe,
    WhenPipe,
    SkeletonComponent,
    LoadErrorComponent,
    ProjectLoadErrorComponent,
    RouterLink,
    GateBadgeComponent,
    IconComponent,
    ListToolbarComponent,
    ProjectHeaderComponent,
  ],
  templateUrl: './merge-requests-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MergeRequestsPageComponent {
  private readonly router = inject(Router);
  private readonly service = inject(ProjectsService);

  /** Route parameter. */
  readonly projectId = input.required<string>();
  /** Query parameter: include merge requests outside the active day window. */
  readonly all = input(false, { transform: booleanAttribute });

  /** Text to find in the number, title or branches. */
  readonly q = input<string, unknown>('', {
    transform: (v) => (typeof v === 'string' ? v : ''),
  });
  /** Only merge requests whose latest analysis has this gate result. */
  readonly gate = input(undefined, {
    transform: (v: unknown): GateStatus | undefined =>
      v === 'Passed' || v === 'Failed' ? v : undefined,
  });
  /** `new` for most new issues first, `title`; the latest analysis first when missing. */
  readonly order = input('', {
    transform: (v: unknown) => (v === 'new' || v === 'title' ? v : ''),
  });

  protected readonly sorts: readonly ToolbarOption[] = [
    { value: '', label: 'Last analyzed' },
    { value: 'new', label: 'Most new issues' },
    { value: 'title', label: 'Title' },
  ];

  protected readonly project = this.service.project(this.projectId);
  private readonly tabTitle = pageTitle(this.project, (p) => ['Merge requests', p.name]);
  protected readonly mergeRequests = this.service.mergeRequests(this.projectId, this.all);

  /** The loaded merge requests that match the search and gate filter, in the order asked for. */
  protected readonly visible = computed<readonly MergeRequestSummary[]>(() => {
    const items = this.mergeRequests.value()?.items ?? [];
    const search = this.q().trim().toLowerCase();
    const gate = this.gate();
    const matches = items.filter(
      (mr) =>
        (!gate || mr.latestAnalysis.gate === gate) &&
        (!search ||
          `#${mr.id} ${mr.title ?? ''} ${mr.sourceBranch} ${mr.targetBranch}`
            .toLowerCase()
            .includes(search)),
    );
    switch (this.order()) {
      case 'new':
        return [...matches].sort(
          (a, b) => b.latestAnalysis.codeNewIssues - a.latestAnalysis.codeNewIssues,
        );
      case 'title':
        return [...matches].sort((a, b) =>
          (a.title ?? a.id).localeCompare(b.title ?? b.id, undefined, { numeric: true }),
        );
      default:
        return matches;
    }
  });

  /** Gate results that occur in the loaded list, with their counts: options without merge requests are left out. */
  protected readonly gates = computed(() => {
    const items = this.mergeRequests.value()?.items ?? [];
    return (['Failed', 'Passed'] as const)
      .map((value) => ({
        value,
        count: items.filter((mr) => mr.latestAnalysis.gate === value).length,
      }))
      .filter((g) => g.count > 0 || g.value === this.gate());
  });

  protected readonly activeFilters = computed<readonly ActiveFilter[]>(() => [
    ...(this.q() ? [{ key: 'q', label: `“${this.q()}”` }] : []),
    ...(this.gate() ? [{ key: 'gate', label: `Gate ${this.gate()!.toLowerCase()}` }] : []),
  ]);

  protected readonly summary = computed(() => {
    const total = this.mergeRequests.value()?.items.length ?? 0;
    const shown = this.visible().length;
    const noun = total === 1 ? 'merge request' : 'merge requests';
    return this.activeFilters().length > 0 ? `${shown} of ${total} ${noun}` : `${total} ${noun}`;
  });

  protected readonly hiddenCount = computed(() => {
    const result = this.mergeRequests.value();
    return result ? Math.max(0, result.totalCount - result.items.length) : 0;
  });

  protected readonly showOlderToggle = computed(() => this.hiddenCount() > 0 || this.all());

  protected setParam(name: 'q' | 'gate' | 'order', value: string): void {
    void this.router.navigate([], {
      queryParams: { [name]: value || null },
      queryParamsHandling: 'merge',
    });
  }

  protected clearFilters(): void {
    void this.router.navigate([], {
      queryParams: { q: null, gate: null },
      queryParamsHandling: 'merge',
    });
  }

  protected toggleOlder(includeAll: boolean): void {
    void this.router.navigate([], {
      queryParams: { all: includeAll ? true : null },
      queryParamsHandling: 'merge',
    });
  }
}
