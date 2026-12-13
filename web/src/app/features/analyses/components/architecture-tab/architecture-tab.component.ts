import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { ArchitectureFilter, ArchitectureTypeSort } from '../../models/architecture.model';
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

/**
 * Coupling and cohesion metrics of an analysis: summary tiles, module-level (namespace/directory)
 * coupling/abstractness/distance, and type-level coupling and LCOM4 cohesion.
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
  readonly filter = input.required<ArchitectureFilter>();
  readonly filterChange = output<Partial<ArchitectureFilter>>();

  protected readonly sorts = ARCHITECTURE_SORTS;
  protected readonly data = this.service.architecture(this.analysisId, this.filter);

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
