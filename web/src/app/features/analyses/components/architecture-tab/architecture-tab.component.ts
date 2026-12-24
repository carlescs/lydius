import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import {
  ArchitectureHealth,
  cycleMembership,
  HEALTH_COLORS,
  languageLabel,
  limitsFor,
  moduleHealth,
  modulesByHealth,
  typeHealth,
  typeKey,
} from '../../models/architecture-health';
import {
  ArchitectureFilter,
  ArchitectureTypeSort,
  ModuleMetrics,
  TypeMetrics,
} from '../../models/architecture.model';
import { AnalysesService } from '../../services/analyses.service';
import { ArchitectureDiagramsComponent } from '../architecture-diagrams/architecture-diagrams.component';

export const ARCHITECTURE_SORTS: readonly {
  readonly value: ArchitectureTypeSort;
  readonly label: string;
}[] = [
  { value: 'Coupling', label: 'Highest efferent coupling (Ce)' },
  { value: 'Cohesion', label: 'Lowest cohesion (LCOM4)' },
  { value: 'Afferent', label: 'Highest afferent coupling (Ca)' },
  { value: 'Instability', label: 'Highest instability (I)' },
  { value: 'Name', label: 'Type name' },
];

/** Modules listed until all of them are asked for. */
const MODULES_SHOWN = 20;

/** Only what the tables load by: changing the diagram, level or selected node must not reload them. */
const sameListFilter = (a: ArchitectureFilter, b: ArchitectureFilter) =>
  a.q === b.q && a.language === b.language && a.sort === b.sort && a.page === b.page;

/**
 * Coupling and cohesion metrics of an analysis: summary tiles, the diagrams, module-level (namespace/directory)
 * coupling/abstractness/distance, and type-level coupling and LCOM4 cohesion. The search and language filter the
 * diagrams and the tables; the tables mark what is in a dependency cycle and what is over the project's limits
 * (ADR 0068, 0071).
 */
@Component({
  selector: 'app-architecture-tab',
  imports: [SkeletonComponent, LoadErrorComponent, ArchitectureDiagramsComponent],
  templateUrl: './architecture-tab.component.html',
  host: { class: 'flex flex-col gap-4' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ArchitectureTabComponent {
  private readonly service = inject(AnalysesService);

  readonly analysisId = input.required<string>();
  /** For links from the diagrams to the analysis's findings. */
  readonly projectId = input<string | undefined>(undefined);
  readonly filter = input.required<ArchitectureFilter>();
  readonly filterChange = output<Partial<ArchitectureFilter>>();

  protected readonly sorts = ARCHITECTURE_SORTS;
  private readonly listFilter = computed(() => this.filter(), { equal: sameListFilter });
  protected readonly data = this.service.architecture(this.analysisId, this.listFilter);

  private readonly moduleCycleOf = computed(() =>
    cycleMembership(this.data.value()?.moduleCycles ?? []),
  );
  private readonly typeCycleOf = computed(() =>
    cycleMembership(this.data.value()?.typeCycles ?? []),
  );

  protected readonly modulesShown = MODULES_SHOWN;
  protected readonly modules = computed(() => {
    const all = modulesByHealth(this.data.value()?.modules ?? []);
    return this.filter().allModules ? all : all.slice(0, MODULES_SHOWN);
  });

  /** How many modules and types are in a dependency cycle. */
  protected readonly cycleCounts = computed(() => ({
    cycles: this.data.value()?.moduleCycles.length ?? 0,
    modules: this.moduleCycleOf().size,
    typeCycles: this.data.value()?.typeCycles.length ?? 0,
  }));

  /** The limits the tables colour by, for the note under them. */
  protected readonly limitNote = computed(() => {
    const d = this.data.value();
    if (!d) return '';
    const languages = [...new Set(d.types.map((t) => t.language))].sort((a, b) =>
      a.localeCompare(b),
    );
    return languages
      .map((l) => {
        const limits = limitsFor(d.limits, l);
        return `${languages.length > 1 ? languageLabel(l) + ': ' : ''}Ce up to ${limits.maxCoupling}, LCOM4 up to ${limits.maxLcom4}`;
      })
      .join(' · ');
  });

  protected moduleCycle(m: ModuleMetrics): number | undefined {
    return this.moduleCycleOf().get(`${m.language}:${m.name}`);
  }

  protected typeCycle(t: TypeMetrics): number | undefined {
    return this.typeCycleOf().get(`${t.language}:${typeKey(t)}`);
  }

  protected distanceColor(m: ModuleMetrics): string | null {
    return this.colorOf(moduleHealth(m));
  }

  protected couplingColor(t: TypeMetrics): string | null {
    const limits = limitsFor(this.data.value()?.limits ?? [], t.language);
    if (t.efferentCoupling > limits.maxCoupling) return this.colorOf('over');
    return typeHealth({ ...t, lcom4: 0 }, limits) === 'near' ? this.colorOf('near') : null;
  }

  protected cohesionColor(t: TypeMetrics): string | null {
    const limits = limitsFor(this.data.value()?.limits ?? [], t.language);
    return t.lcom4 > limits.maxLcom4 ? this.colorOf('over') : null;
  }

  /** A cell's left border colour; none when within limits. */
  private colorOf(health: ArchitectureHealth): string | null {
    return health === 'within' ? null : HEALTH_COLORS[health];
  }

  protected readonly totalPages = computed(() => {
    const val = this.data.value();
    if (!val || val.pageSize <= 0) {
      return 1;
    }

    return Math.max(1, Math.ceil(val.totalTypes / val.pageSize));
  });

  protected setSearch(q: string): void {
    this.filterChange.emit({ q: q.trim() || undefined, page: 1 });
  }

  protected setLanguage(language: string): void {
    this.filterChange.emit({ language: language || undefined, page: 1 });
  }

  protected setSort(sort: string): void {
    this.filterChange.emit({ sort: sort as ArchitectureTypeSort, page: 1 });
  }

  protected goToPage(page: number): void {
    this.filterChange.emit({ page });
  }
}
