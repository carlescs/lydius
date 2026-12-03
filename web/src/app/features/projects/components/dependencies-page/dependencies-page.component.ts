import { DatePipe } from '@angular/common';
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
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { DependencyFilter, DependencySort, DependencyView } from '../../models/dependency.model';
import { matches } from '../../services/dependency-graph';
import { ProjectsService } from '../../services/projects.service';
import { DependencyGridComponent } from '../dependency-grid/dependency-grid.component';
import { DependencyTreeComponent } from '../dependency-tree/dependency-tree.component';
import { ProjectHeaderComponent } from '../project-header/project-header.component';

const toView = (value: unknown): DependencyView => (value === 'tree' ? 'tree' : 'grid');
const toSort = (value: unknown): DependencySort => (value === 'severity' ? 'severity' : 'name');

/**
 * `/projects/:projectId/dependencies?branch=…&view=tree&q=…&lockfile=…&vulnerable=true&sort=severity&page=2`:
 * the dependencies tab of a project: the packages found by the latest analysis of a branch (the main branch by default), as a grid or
 * as a tree. All page state lives in the query string, so views can be linked and reloaded.
 */
@Component({
  selector: 'app-dependencies-page',
  imports: [
    DatePipe,
    RouterLink,
    ShortShaPipe,
    DependencyGridComponent,
    DependencyTreeComponent,
    ProjectHeaderComponent,
  ],
  templateUrl: './dependencies-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DependenciesPageComponent {
  private readonly router = inject(Router);
  private readonly service = inject(ProjectsService);

  /** Route parameter. */
  readonly projectId = input.required<string>();
  /** Query parameters. */
  readonly branch = input<string | undefined>();
  readonly view = input('grid', { transform: toView });
  readonly q = input<string | undefined>();
  readonly lockfile = input<string | undefined>();
  readonly vulnerable = input(false, { transform: booleanAttribute });
  readonly sort = input('name', { transform: toSort });
  readonly page = input(1, { transform: (v: unknown) => Math.max(1, numberAttribute(v, 1)) });

  protected readonly project = this.service.project(this.projectId);

  protected readonly selectedBranch = computed(() => {
    const branches = this.project.value()?.branches ?? [];
    const wanted = this.branch();
    return (wanted ? branches.find((b) => b.name === wanted) : undefined) ?? branches[0];
  });

  protected readonly analysis = computed(() => this.selectedBranch()?.latestAnalysis ?? undefined);
  protected readonly dependencies = this.service.dependencies(computed(() => this.analysis()?.id));

  protected readonly filter = computed<DependencyFilter>(() => ({
    query: this.q()?.trim() || undefined,
    lockfile: this.lockfile() || undefined,
    vulnerableOnly: this.vulnerable(),
  }));

  protected readonly items = computed(() =>
    this.dependencies.hasValue() ? this.dependencies.value().items : [],
  );

  protected readonly filtered = computed(() => {
    const filter = this.filter();
    return this.items().filter((d) => matches(d, filter));
  });

  protected readonly lockfiles = computed(() => [
    ...new Set(this.items().map((d) => d.manifestPath)),
  ]);

  protected readonly counts = computed(() => {
    const items = this.items();
    return {
      total: items.length,
      direct: items.filter((d) => d.isDirect).length,
      vulnerable: items.filter((d) => d.advisories.length > 0).length,
    };
  });

  protected readonly hasFilter = computed(() => {
    const f = this.filter();
    return !!f.query || !!f.lockfile || f.vulnerableOnly;
  });

  protected selectBranch(name: string): void {
    this.navigate({ branch: name, page: null });
  }

  protected setView(view: DependencyView): void {
    this.navigate({ view: view === 'grid' ? null : view });
  }

  protected setQuery(query: string): void {
    // Typing should not leave one history entry per key.
    this.navigate({ q: query.trim() ? query : null, page: null }, true);
  }

  protected setLockfile(lockfile: string): void {
    this.navigate({ lockfile: lockfile || null, page: null });
  }

  protected setVulnerableOnly(vulnerableOnly: boolean): void {
    this.navigate({ vulnerable: vulnerableOnly ? true : null, page: null });
  }

  protected setSort(sort: DependencySort): void {
    this.navigate({ sort: sort === 'name' ? null : sort, page: null });
  }

  protected goToPage(page: number): void {
    this.navigate({ page: page > 1 ? page : null });
  }

  protected clearFilters(): void {
    this.navigate({ q: null, lockfile: null, vulnerable: null, page: null });
  }

  private navigate(
    queryParams: Record<string, string | number | boolean | null>,
    replaceUrl = false,
  ): void {
    void this.router.navigate([], { queryParams, queryParamsHandling: 'merge', replaceUrl });
  }
}
