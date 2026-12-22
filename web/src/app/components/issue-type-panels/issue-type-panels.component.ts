import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Params, RouterLink } from '@angular/router';
import { AnalysisSummary, hasBlockingIssues } from '../../models/analysis.model';
import { IconComponent, IconName } from '../icon/icon.component';

interface IssueTypePanel {
  readonly id: 'code' | 'code-smells' | 'hotspots' | 'advisories';
  /** The fixed list's `?category=`. */
  readonly category: 'code' | 'code-smells' | 'hotspots' | 'advisories';
  readonly label: string;
  readonly icon: IconName;
  readonly tab: 'findings' | 'code-smells' | 'hotspots' | 'advisories';
  readonly total: number;
  readonly newCount: number;
  readonly existingCount: number;
  readonly fixedCount: number;
  readonly dismissedCount: number;
}

/**
 * Four summary panels — one for each finding type (Code issues, Code smells, Security hotspots,
 * Vulnerabilities) — showing total, new, existing, fixed, and dismissed counts.
 */
@Component({
  selector: 'app-issue-type-panels',
  imports: [RouterLink, IconComponent],
  templateUrl: './issue-type-panels.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class IssueTypePanelsComponent {
  readonly analysis = input.required<AnalysisSummary>();
  readonly baseLink = input<string | readonly string[]>([]);
  readonly defaultTab = input<string | null>(null);
  readonly blocking = input<boolean | null>(null);

  protected readonly panels = computed<readonly IssueTypePanel[]>(() => {
    const a = this.analysis();
    const b = a.breakdown;
    const codeSmellNew = a.codeSmellNewIssues ?? 0;
    const codeSmellExisting = a.codeSmellExistingIssues ?? 0;
    const hotspotNew = a.hotspotNewIssues ?? 0;
    const hotspotExisting = a.hotspotExistingIssues ?? 0;

    return [
      {
        id: 'code',
        category: 'code',
        label: 'Code issues',
        icon: 'code',
        tab: 'findings',
        total: a.codeNewIssues + a.codeExistingIssues,
        newCount: a.codeNewIssues,
        existingCount: a.codeExistingIssues,
        fixedCount: b?.code.fixed ?? 0,
        dismissedCount: b?.code.dismissed ?? 0,
      },
      {
        id: 'code-smells',
        category: 'code-smells',
        label: 'Code smells',
        icon: 'wrench',
        tab: 'code-smells',
        total: codeSmellNew + codeSmellExisting,
        newCount: codeSmellNew,
        existingCount: codeSmellExisting,
        fixedCount: b?.codeSmells.fixed ?? 0,
        dismissedCount: b?.codeSmells.dismissed ?? 0,
      },
      {
        id: 'hotspots',
        category: 'hotspots',
        label: 'Security hotspots',
        icon: 'shield',
        tab: 'hotspots',
        total: hotspotNew + hotspotExisting,
        newCount: hotspotNew,
        existingCount: hotspotExisting,
        fixedCount: b?.hotspots.fixed ?? 0,
        dismissedCount: b?.hotspots.dismissed ?? 0,
      },
      {
        id: 'advisories',
        category: 'advisories',
        label: 'Vulnerabilities',
        icon: 'package',
        tab: 'advisories',
        total: a.advisoryNewIssues + a.advisoryExistingIssues,
        newCount: a.advisoryNewIssues,
        existingCount: a.advisoryExistingIssues,
        fixedCount: b?.advisories.fixed ?? 0,
        dismissedCount: b?.advisories.dismissed ?? 0,
      },
    ];
  });

  protected tabParams(tab: string, extra: Params = {}): Params {
    return { tab: tab === this.defaultTab() ? null : tab, ...extra };
  }

  /** A count links to the whole of what it counts, not only its blocking issues (ADR 0070). */
  protected listParams(tab: string, extra: Params = {}): Params {
    const failed = this.blocking() !== null || hasBlockingIssues(this.analysis());
    return this.tabParams(tab, failed ? { ...extra, blocking: false } : extra);
  }
}
