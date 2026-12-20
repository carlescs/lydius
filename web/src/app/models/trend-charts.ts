import { formatDate } from '@angular/common';
import { CoveragePercentPipe } from '../pipes/coverage-percent.pipe';
import { TrendPoint } from '../features/projects/models/project.model';
import { ColumnDatum, LineDatum } from './chart.model';

/** Columns of the issues-by-severity chart, one per analysis of a trend (oldest first). */
export function trendColumns(
  projectId: string,
  points: readonly TrendPoint[],
  locale: string,
): ColumnDatum[] {
  return points.map(
    ({ analysis, severities, advisorySeverities, hotspotSeverities, codeSmellSeverities }) => {
      const values: Record<string, number> = {};
      for (const list of [severities, codeSmellSeverities, hotspotSeverities, advisorySeverities]) {
        if (!list) continue;
        for (const s of list) {
          values[s.severity] = (values[s.severity] ?? 0) + s.count;
        }
      }
      return {
        key: analysis.id,
        label: formatDate(analysis.createdAt, 'MMM d', locale),
        title: `${formatDate(analysis.createdAt, 'medium', locale)} · ${analysis.commitSha.slice(0, 7)}`,
        note: `Quality gate ${analysis.gate === 'Passed' ? '✓ passed' : '✕ failed'} · ${analysis.newIssues} new, ${analysis.fixedIssues} fixed`,
        values,
        link: ['/projects', projectId, 'analyses', analysis.id],
      };
    },
  );
}

/** Points of the line-coverage chart: the analyses of a trend that uploaded coverage. */
export function coverageLinePoints(
  projectId: string,
  points: readonly TrendPoint[],
  locale: string,
  percent: CoveragePercentPipe,
): LineDatum[] {
  return points.flatMap(({ analysis }) => {
    const coverage = analysis.coverage;
    if (coverage?.linePercent == null) return [];
    const branches = percent.transform(coverage.branchPercent);
    return [
      {
        key: analysis.id,
        label: formatDate(analysis.createdAt, 'MMM d', locale),
        title: `${formatDate(analysis.createdAt, 'medium', locale)} · ${analysis.commitSha.slice(0, 7)}`,
        value: coverage.linePercent,
        note: `${coverage.coveredLines.toLocaleString('en-US')} of ${coverage.coverableLines.toLocaleString('en-US')} lines${coverage.branchPercent == null ? '' : ` · ${branches} of branches`}`,
        link: ['/projects', projectId, 'analyses', analysis.id],
      },
    ];
  });
}
