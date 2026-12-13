import { ScrollingModule } from '@angular/cdk/scrolling';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { IconComponent } from '../../../../components/icon/icon.component';
import { InfiniteScrollFooterComponent } from '../../../../components/virtual-scroll/infinite-scroll-footer.component';
import { InfiniteVirtualScrollDirective } from '../../../../components/virtual-scroll/infinite-virtual-scroll.directive';
import { createInfiniteList } from '../../../../components/virtual-scroll/infinite-list';
import { CoveragePercentPipe } from '../../../../pipes/coverage-percent.pipe';
import {
  COVERAGE_SORTS,
  CoverageFileItem,
  CoverageFilter,
  CoverageSort,
  lineRanges,
} from '../../models/coverage.model';
import { AnalysesService } from '../../services/analyses.service';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';

/**
 * An analysis's code coverage (ADR 0051): totals, then its files, sorted and filtered as the
 * query string says; a file opens to list the lines no test ran, and those of them that changed.
 * Only line numbers reach the dashboard, never the code.
 */
@Component({
  selector: 'app-coverage-tab',
  imports: [
    ScrollingModule,
    SkeletonComponent,
    LoadErrorComponent,
    IconComponent,
    InfiniteScrollFooterComponent,
    InfiniteVirtualScrollDirective,
    CoveragePercentPipe,
  ],
  templateUrl: './coverage-tab.component.html',
  host: { class: 'flex flex-col gap-4' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CoverageTabComponent {
  private readonly service = inject(AnalysesService);

  readonly analysisId = input.required<string>();
  readonly filter = input.required<CoverageFilter>();
  readonly filterChange = output<Partial<CoverageFilter>>();

  protected readonly sorts = COVERAGE_SORTS;
  protected readonly trackByPath = (_: number, f: CoverageFileItem) => f.path;
  protected readonly files = createInfiniteList(
    (page) =>
      this.service.coverage(
        this.analysisId,
        computed(() => ({ ...this.filter(), page: page() })),
      ),
    {
      resetKey: computed(() =>
        JSON.stringify({
          id: this.analysisId(),
          file: this.filter().file,
          newOnly: this.filter().newOnly,
          sort: this.filter().sort,
        }),
      ),
    },
  );

  /** The file whose lines are shown. */
  protected readonly openFile = signal<string | undefined>(undefined);
  protected readonly detail = this.service.coverageFile(this.analysisId, this.openFile);

  /** Changed lines of the open file that no test ran. */
  protected readonly uncoveredNew = computed(() => {
    if (!this.detail.hasValue()) {
      return '';
    }
    const { lines, changedLines } = this.detail.value();
    const changed = new Set(changedLines);
    return lineRanges(lines.filter((l) => l[1] === 0 && changed.has(l[0])).map((l) => l[0]));
  });

  protected toggle(path: string): void {
    this.openFile.update((open) => (open === path ? undefined : path));
  }

  protected search(value: string): void {
    this.filterChange.emit({ file: value.trim() || undefined });
  }

  protected setNewOnly(newOnly: boolean): void {
    this.filterChange.emit({ newOnly });
  }

  protected setSort(sort: string): void {
    this.filterChange.emit({ sort: sort as CoverageSort });
  }
}
