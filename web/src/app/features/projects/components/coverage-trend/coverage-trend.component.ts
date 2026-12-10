import { formatDate } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  LOCALE_ID,
} from '@angular/core';
import { LineChartComponent } from '../../../../components/charts/line-chart/line-chart.component';
import { LineDatum } from '../../../../models/chart.model';
import { CoveragePercentPipe } from '../../../../pipes/coverage-percent.pipe';
import { TrendPoint } from '../../models/project.model';

/**
 * Line coverage over the analyses of a trend (a branch's or a merge request's), as a card with a
 * line chart. The axis starts zoomed to the values; a click on it shows 0–100%. Renders nothing
 * until two analyses uploaded coverage.
 */
@Component({
  selector: 'app-coverage-trend',
  imports: [LineChartComponent],
  templateUrl: './coverage-trend.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block min-w-0 empty:hidden' },
})
export class CoverageTrendComponent {
  private readonly locale = inject(LOCALE_ID);
  private readonly percent = new CoveragePercentPipe();

  /** The trend, oldest first. */
  readonly points = input.required<readonly TrendPoint[]>();
  /** What the analyses belong to: "main", "MR #42". */
  readonly subject = input.required<string>();
  /** What an analysis is called: "analyses" on a branch, "runs" on a merge request. */
  readonly noun = input('analyses');
  /** Heading level of the card: the project page uses h2, the merge request page h3. */
  readonly headingLevel = input<2 | 3>(2);

  /** Line coverage of the analyses that uploaded coverage, oldest first. */
  protected readonly data = computed((): LineDatum[] =>
    this.points().flatMap(({ analysis }) => {
      const coverage = analysis.coverage;
      if (coverage?.linePercent == null) return [];
      const lines = `${coverage.coveredLines.toLocaleString('en-US')} of ${coverage.coverableLines.toLocaleString('en-US')} lines`;
      return [
        {
          key: analysis.id,
          label: formatDate(analysis.createdAt, 'MMM d', this.locale),
          title: `${formatDate(analysis.createdAt, 'medium', this.locale)} · ${analysis.commitSha.slice(0, 7)}`,
          value: coverage.linePercent,
          note:
            coverage.branchPercent == null
              ? lines
              : `${lines} · ${this.percent.transform(coverage.branchPercent)} of branches`,
          link: ['/analyses', analysis.id],
        },
      ];
    }),
  );

  protected readonly formatPercent = (value: number) => this.percent.transform(value);
}
