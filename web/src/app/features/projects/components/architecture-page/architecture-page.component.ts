import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  numberAttribute,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ProjectLoadErrorComponent } from '../project-load-error/project-load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { WhenPipe } from '../../../../pipes/when.pipe';
import { pageTitle } from '../../../../services/page-title';
import { ArchitectureTabComponent } from '../../../analyses/components/architecture-tab/architecture-tab.component';
import {
  ArchitectureFilter,
  ArchitectureLevel,
  ArchitectureTypeSort,
  ArchitectureView,
} from '../../../analyses/models/architecture.model';
import { ProjectsService } from '../../services/projects.service';
import { ProjectHeaderComponent } from '../project-header/project-header.component';

const VALID_SORTS: readonly ArchitectureTypeSort[] = [
  'Coupling',
  'Afferent',
  'Instability',
  'Cohesion',
  'Name',
];

const toSort = (value: unknown): ArchitectureTypeSort =>
  VALID_SORTS.find((s) => s === value) ?? 'Coupling';
const toView = (value: unknown): ArchitectureView | undefined =>
  value === 'map' || value === 'main-sequence' || value === 'treemap' ? value : undefined;
const toLevel = (value: unknown): ArchitectureLevel | undefined =>
  value === 'types' ? value : undefined;

/**
 * A filter's new query parameter: undefined (kept as it is) when the patch does not have it, null (removed) when it is
 * not set or has its default.
 */
function changedParam<K extends keyof ArchitectureFilter>(
  patch: Partial<ArchitectureFilter>,
  key: K,
  defaultValue?: ArchitectureFilter[K],
): ArchitectureFilter[K] | null | undefined {
  if (!(key in patch)) return undefined;
  const value = patch[key];
  return value === undefined || value === defaultValue ? null : value;
}

/**
 * `/projects/:projectId/architecture?branch=…&q=…&language=…&sort=…&page=…&view=…&level=…&node=…&cycles=true`:
 * the architecture tab of a project: coupling and cohesion diagrams and metrics from the latest
 * analysis of a branch (the main branch by default).
 */
@Component({
  selector: 'app-architecture-page',
  imports: [
    RouterLink,
    ShortShaPipe,
    WhenPipe,
    SkeletonComponent,
    ProjectLoadErrorComponent,
    ProjectHeaderComponent,
    ArchitectureTabComponent,
  ],
  templateUrl: './architecture-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ArchitecturePageComponent {
  private readonly router = inject(Router);
  private readonly service = inject(ProjectsService);

  /** Route parameter. */
  readonly projectId = input.required<string>();
  /** Query parameters. */
  readonly branch = input<string | undefined>();
  readonly allBranches = input(false, { transform: booleanAttribute });
  readonly q = input<string | undefined>();
  readonly language = input<string | undefined>();
  readonly sort = input('Coupling', { transform: toSort });
  readonly page = input(1, { transform: (v: unknown) => Math.max(1, numberAttribute(v, 1)) });
  /** The diagrams' state (ADR 0071). */
  readonly view = input(undefined, { transform: toView });
  readonly level = input(undefined, { transform: toLevel });
  readonly node = input<string | undefined>();
  readonly cycles = input(false, { transform: booleanAttribute });
  readonly modules = input<string | undefined>();

  protected readonly project = this.service.project(this.projectId, {
    branch: this.branch,
    includeAllBranches: this.allBranches,
  });
  private readonly tabTitle = pageTitle(this.project, (p) => ['Architecture', p.name]);

  protected readonly selectedBranch = computed(() => {
    const branches = this.project.hasValue() ? this.project.value().branches : [];
    const wanted = this.branch();
    return (wanted ? branches.find((b) => b.name === wanted) : undefined) ?? branches[0];
  });

  protected readonly analysis = computed(() => this.selectedBranch()?.latestAnalysis ?? undefined);

  protected readonly filter = computed<ArchitectureFilter>(() => ({
    q: this.q(),
    language: this.language(),
    sort: this.sort(),
    page: this.page(),
    view: this.view(),
    level: this.level(),
    node: this.node() || undefined,
    cycles: this.cycles() || undefined,
    allModules: this.modules() === 'all' || undefined,
  }));

  protected selectBranch(name: string): void {
    this.updateQuery({ branch: name, page: null, node: null });
  }

  protected toggleAllBranches(all: boolean): void {
    this.updateQuery({ allBranches: all ? 'true' : null });
  }

  protected updateFilter(patch: Partial<ArchitectureFilter>): void {
    this.updateQuery({
      q: patch.q === undefined && 'q' in patch ? null : patch.q,
      language: patch.language === undefined && 'language' in patch ? null : patch.language,
      sort: patch.sort === 'Coupling' ? null : patch.sort,
      page: patch.page !== undefined && patch.page <= 1 ? null : patch.page,
      view: changedParam(patch, 'view', 'graph'),
      level: changedParam(patch, 'level', 'modules'),
      node: changedParam(patch, 'node'),
      cycles: changedParam(patch, 'cycles', false) && 'true',
      modules: changedParam(patch, 'allModules', false) && 'all',
    });
  }

  private updateQuery(
    queryParams: Record<string, string | number | boolean | null | undefined>,
  ): void {
    this.router.navigate([], {
      queryParams,
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }
}
