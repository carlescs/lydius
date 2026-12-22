import { Pipe, PipeTransform } from '@angular/core';
import { AnalysisSummary } from '../models/analysis.model';

/** Dismissed issues of one category, and the analysis tab that lists them. */
export interface DismissedCount {
  readonly tab: 'findings' | 'code-smells' | 'hotspots' | 'advisories';
  readonly label: string;
  readonly count: number;
}

/**
 * An analysis's dismissed issues per category, leaving out categories without any: each tab lists only its own, so
 * one total could not link to what it counts.
 */
@Pipe({ name: 'dismissedCounts' })
export class DismissedCountsPipe implements PipeTransform {
  transform(a: AnalysisSummary): readonly DismissedCount[] {
    const b = a.breakdown;
    const counts: DismissedCount[] = [
      { tab: 'findings', label: 'dismissed', count: b?.code.dismissed ?? 0 },
      { tab: 'code-smells', label: 'dismissed code smells', count: b?.codeSmells.dismissed ?? 0 },
      { tab: 'hotspots', label: 'dismissed hotspots', count: b?.hotspots.dismissed ?? 0 },
      { tab: 'advisories', label: 'dismissed advisories', count: b?.advisories.dismissed ?? 0 },
    ];
    return counts.filter((c) => c.count > 0);
  }
}
