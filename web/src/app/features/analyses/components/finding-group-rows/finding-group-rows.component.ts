import { NgTemplateOutlet } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  linkedSignal,
  output,
  TemplateRef,
  viewChild,
} from '@angular/core';
import { IconComponent } from '../../../../components/icon/icon.component';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { GROUP_ROWS_MAX, GROUP_ROWS_STEP } from '../../models/finding-groups';
import { findingRows } from '../../models/finding-rows';
import {
  FindingFilter,
  FindingGroupBy,
  FindingGroupSummary,
  FindingItem,
  FindingScope,
} from '../../models/finding.model';
import { AnalysesService } from '../../services/analyses.service';

/**
 * One group of a grouped findings list, as a table body: the header (name, count, worst severity, new findings)
 * is a button that folds the group, and the group's findings are fetched when it is opened, so the counts cover
 * the whole filtered list and not one page (ADR 0058). It loads {@link GROUP_ROWS_STEP} at a time, up to
 * {@link GROUP_ROWS_MAX}.
 */
@Component({
  selector: 'tbody[appFindingGroupRows]',
  imports: [NgTemplateOutlet, IconComponent, SeverityBadgeComponent],
  templateUrl: './finding-group-rows.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FindingGroupRowsComponent {
  private readonly service = inject(AnalysesService);
  private readonly destroyRef = inject(DestroyRef);

  readonly analysisId = input.required<string>();
  readonly group = input.required<FindingGroupSummary>();
  readonly groupBy = input.required<FindingGroupBy>();
  /** The list's filter; the group's own findings are asked with it. */
  readonly filter = input.required<FindingFilter>();
  readonly scope = input<FindingScope>('analysis');
  readonly open = input(false);
  readonly limit = input(GROUP_ROWS_STEP);
  /** The table's row template, given a `FindingRow` as `$implicit`. */
  readonly rowTemplate = input.required<TemplateRef<unknown>>();
  /** The table's checkbox template, given findings as `$implicit` and a `label`; null without checkboxes. */
  readonly tickTemplate = input<TemplateRef<unknown> | null>(null);
  readonly columns = input(3);
  /** Whether a repeated issue of the table is open (ADR 0072). */
  readonly isRepeatOpen = input<(openKey: string) => boolean>(() => false);
  readonly toggled = output<void>();
  readonly limitChange = output<number>();

  protected readonly maximum = GROUP_ROWS_MAX;
  private readonly moreRow = viewChild<ElementRef<HTMLElement>>('moreRow');

  constructor() {
    if (typeof IntersectionObserver !== 'undefined') {
      const observer = new IntersectionObserver(
        (entries) => {
          if (
            entries.some((e) => e.isIntersecting) &&
            this.canShowMore() &&
            !this.rows.isLoading()
          ) {
            this.showMore();
          }
        },
        { rootMargin: '200px' },
      );
      effect((onCleanup) => {
        const el = this.moreRow()?.nativeElement;
        if (!el) return;
        observer.observe(el);
        onCleanup(() => observer.unobserve(el));
      });
      this.destroyRef.onDestroy(() => observer.disconnect());
    }
  }

  private readonly groupFilter = computed<FindingFilter>(() => ({
    ...this.filter(),
    groupBy: this.groupBy(),
    group: this.group().key,
    page: 1,
    pageSize: this.limit(),
  }));

  // Only an open group loads its findings.
  protected readonly rows = this.service.findings(
    computed(() => (this.open() ? this.analysisId() : undefined)),
    this.groupFilter,
    this.scope(),
  );

  /** The findings loaded so far; they stay on screen while more are fetched. */
  protected readonly items = linkedSignal<FindingItem[] | undefined, readonly FindingItem[]>({
    source: () => this.rows.value()?.items as FindingItem[] | undefined,
    computation: (items, previous) => items ?? previous?.value ?? [],
  });

  /** The group's rows: its findings, with repeated issues folded; keys are kept apart from other groups'. */
  protected readonly findingRows = computed(() =>
    findingRows(this.items(), this.isRepeatOpen(), this.group().key),
  );

  protected readonly canShowMore = computed(
    () => this.items().length < Math.min(this.group().count, GROUP_ROWS_MAX),
  );

  protected showMore(): void {
    this.limitChange.emit(Math.min(this.limit() + GROUP_ROWS_STEP, GROUP_ROWS_MAX));
  }
}
