import { ChangeDetectionStrategy, Component, computed, input, linkedSignal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { compactNumber } from '../../../../components/charts/chart-scale';
import { SegmentedBarComponent } from '../../../../components/charts/segmented-bar/segmented-bar.component';
import { DotPagerComponent } from '../../../../components/dot-pager/dot-pager.component';
import { Severity } from '../../../../models/analysis.model';
import { BarPart, severityParts } from '../../../../models/chart.model';
import { ProjectHealth } from '../../models/overview.model';

/** Tiles on a page: two rows of four, or four rows of two on narrow screens. */
export const STATS_PER_PAGE = 8;

/** Swipe distance, in pixels, that turns the page on touch screens. */
const SWIPE = 40;

/** Colour of a tile: its most severe open issue, green when nothing is open. */
const SEVERITY_TONE: Readonly<Record<Severity, string>> = {
  Critical: 'var(--color-severity-critical)',
  High: 'var(--color-severity-high)',
  Medium: 'var(--color-severity-medium)',
  Low: 'var(--color-severity-low)',
  Info: 'var(--color-severity-info)',
};

/** What the tiles count: code issues, or the dependency advisories (ADR 0057). */
export type PanelCategory = 'issues' | 'advisories';

export interface StatTile {
  readonly id: string;
  readonly name: string;
  readonly open: number;
  readonly value: string;
  /** CSS colour of the tile (`--stat-tone`). */
  readonly tone: string;
  readonly detail: string;
  readonly gateFailed: boolean;
  readonly parts: readonly BarPart[];
}

function tile(project: ProjectHealth, category: PanelCategory): StatTile {
  const counted =
    category === 'advisories' ? (project.advisorySeverities ?? []) : project.severities;
  const open = counted.reduce((sum, s) => sum + s.count, 0);
  const shown = counted.filter((s) => s.count > 0);
  const analyzed = !!project.latestMainAnalysis;
  return {
    id: project.id,
    name: project.name,
    open,
    value: analyzed ? compactNumber(open) : '–',
    tone: !analyzed
      ? 'var(--color-fg-muted)'
      : shown.length > 0
        ? SEVERITY_TONE[shown[0].severity]
        : 'var(--color-success)',
    detail: !analyzed
      ? 'Not analyzed yet'
      : shown.length > 0
        ? shown
            .slice(0, 2)
            .map((s) => `${compactNumber(s.count)} ${s.severity.toLowerCase()}`)
            .join(' · ')
        : '✓ Nothing open',
    gateFailed: project.latestMainAnalysis?.gate === 'Failed',
    parts: severityParts(counted),
  };
}

/**
 * Open issues (or dependency advisories) of each project as stat tiles, in the order given, eight to a page with a dot page
 * indicator. A tile shows the latest main-branch count, coloured by the most severe issue, and
 * opens its project. Pages turn with the dots, the arrow keys or a swipe.
 */
@Component({
  selector: 'app-open-issues-panel',
  imports: [RouterLink, DotPagerComponent, SegmentedBarComponent],
  templateUrl: './open-issues-panel.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex flex-col gap-3' },
})
export class OpenIssuesPanelComponent {
  readonly projects = input.required<readonly ProjectHealth[]>();
  /** Open code issues (the default) or dependency advisories. */
  readonly category = input<PanelCategory>('issues');
  protected readonly noun = computed(() =>
    this.category() === 'advisories' ? 'dependency advisories' : 'issues',
  );
  protected readonly title = computed(() =>
    this.category() === 'advisories'
      ? 'Dependency advisories by project'
      : 'Open issues by project',
  );

  protected readonly pageCount = computed(() =>
    Math.max(1, Math.ceil(this.projects().length / STATS_PER_PAGE)),
  );
  /** Kept when the projects change, unless that page no longer exists. */
  protected readonly page = linkedSignal<number, number>({
    source: this.pageCount,
    computation: (count, previous) => Math.min(previous?.value ?? 0, count - 1),
  });
  /** Which way the last page turn went, for the slide-in. */
  protected readonly direction = linkedSignal<number, 'next' | 'previous'>({
    source: this.page,
    computation: (page, previous) => (previous && page < previous.source ? 'previous' : 'next'),
  });

  protected readonly tiles = computed(() => {
    const start = this.page() * STATS_PER_PAGE;
    return this.projects()
      .slice(start, start + STATS_PER_PAGE)
      .map((p) => tile(p, this.category()));
  });
  /** Empty slots that keep the last page as tall as the others. */
  protected readonly fillers = computed(() =>
    this.pageCount() > 1 ? Array.from({ length: STATS_PER_PAGE - this.tiles().length }) : [],
  );

  private touchX: number | undefined;

  protected touchStart(event: TouchEvent): void {
    this.touchX = event.touches.length === 1 ? event.touches[0].clientX : undefined;
  }

  protected touchEnd(event: TouchEvent): void {
    if (this.touchX === undefined) return;
    const dx = event.changedTouches[0].clientX - this.touchX;
    this.touchX = undefined;
    if (Math.abs(dx) < SWIPE) return;
    const page = this.page() + (dx < 0 ? 1 : -1);
    if (page >= 0 && page < this.pageCount()) this.page.set(page);
  }
}
