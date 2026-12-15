import {
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
  linkedSignal,
  signal,
} from '@angular/core';
import { IconComponent } from '../../../../components/icon/icon.component';
import { RouterLink } from '@angular/router';
import { compactNumber } from '../../../../components/charts/chart-scale';
import { DotPagerComponent } from '../../../../components/dot-pager/dot-pager.component';
import { SegmentedBarComponent } from '../../../../components/charts/segmented-bar/segmented-bar.component';
import { Severity } from '../../../../models/analysis.model';
import { BarPart, severityParts } from '../../../../models/chart.model';
import { ProjectHealth, SeverityCount } from '../../models/overview.model';

/** Rows on a page. */
export const ROWS_PER_PAGE = 5;

/** Swipe distance, in pixels, that turns the page on touch screens. */
const SWIPE = 40;

export type PanelSort = 'issues' | 'advisories' | 'name';

export const PANEL_SORTS: readonly { readonly key: PanelSort; readonly label: string }[] = [
  { key: 'issues', label: 'Code issues' },
  { key: 'advisories', label: 'Advisories' },
  { key: 'name', label: 'Name' },
];

/** Colour of a figure: its most severe open item, green when nothing is open. */
const SEVERITY_TONE: Readonly<Record<Severity, string>> = {
  Critical: 'var(--color-severity-critical)',
  High: 'var(--color-severity-high)',
  Medium: 'var(--color-severity-medium)',
  Low: 'var(--color-severity-low)',
  Info: 'var(--color-severity-info)',
};

/** One of the two figures of a row: code issues or dependency advisories. */
export interface HealthFigure {
  readonly open: number;
  readonly value: string;
  readonly tone: string;
  readonly detail: string;
  /** Analyzed with nothing open: the detail gets a check mark. */
  readonly clear: boolean;
  readonly severe: number;
  readonly parts: readonly BarPart[];
}

/** A figure with what links it to its page. */
export interface LabelledFigure extends HealthFigure {
  readonly key: 'issues' | 'advisories';
  readonly label: string;
  /** Page of the project that lists the items. */
  readonly path: 'issues' | 'dependencies';
}

export interface HealthRow {
  readonly id: string;
  readonly name: string;
  readonly analyzed: boolean;
  readonly gateFailed: boolean;
  readonly issues: HealthFigure;
  readonly advisories: HealthFigure;
  readonly figures: readonly LabelledFigure[];
}

function figure(counts: readonly SeverityCount[], analyzed: boolean): HealthFigure {
  const open = counts.reduce((sum, s) => sum + s.count, 0);
  const shown = counts.filter((s) => s.count > 0);
  return {
    open,
    value: analyzed ? compactNumber(open) : '–',
    tone: !analyzed
      ? 'var(--color-fg-muted)'
      : shown.length > 0
        ? SEVERITY_TONE[shown[0].severity]
        : 'var(--color-success)',
    detail: !analyzed
      ? 'Not analyzed'
      : shown.length > 0
        ? shown
            .slice(0, 2)
            .map((s) => `${compactNumber(s.count)} ${s.severity.toLowerCase()}`)
            .join(' · ')
        : 'Nothing open',
    clear: analyzed && shown.length === 0,
    severe: counts
      .filter((s) => s.severity === 'Critical' || s.severity === 'High')
      .reduce((sum, s) => sum + s.count, 0),
    parts: severityParts(counts),
  };
}

function row(project: ProjectHealth): HealthRow {
  const analyzed = !!project.latestMainAnalysis;
  const issues = figure(project.severities, analyzed);
  const advisories = figure(project.advisorySeverities ?? [], analyzed);
  return {
    id: project.id,
    name: project.name,
    analyzed,
    gateFailed: project.latestMainAnalysis?.gate === 'Failed',
    issues,
    advisories,
    figures: [
      { ...issues, key: 'issues', label: 'Code issues', path: 'issues' },
      { ...advisories, key: 'advisories', label: 'Dependency advisories', path: 'dependencies' },
    ],
  };
}

/** Most severe first, then the most open, analyzed before not, then by name. */
function byFigure(key: 'issues' | 'advisories') {
  return (a: HealthRow, b: HealthRow) =>
    b[key].severe - a[key].severe ||
    b[key].open - a[key].open ||
    Number(b.analyzed) - Number(a.analyzed) ||
    a.name.localeCompare(b.name);
}

/**
 * The code issues and dependency advisories (ADR 0057) of each project, one row per project with
 * the two figures side by side, each coloured by its most severe item and drawn as a severity bar.
 * Figures open the project's issues and dependencies pages. Sorted by either figure or by name;
 * long lists are paged, five rows at a time, with a dot pager (also arrow keys and swipes).
 */
@Component({
  selector: 'app-project-health-panel',
  imports: [RouterLink, DotPagerComponent, IconComponent, SegmentedBarComponent],
  templateUrl: './project-health-panel.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex flex-col gap-3' },
})
export class ProjectHealthPanelComponent {
  readonly projects = input.required<readonly ProjectHealth[]>();

  protected readonly sorts = PANEL_SORTS;
  protected readonly sort = signal<PanelSort>('issues');

  private readonly sorted = computed(() => {
    const rows = this.projects().map(row);
    const sort = this.sort();
    return rows.sort(sort === 'name' ? (a, b) => a.name.localeCompare(b.name) : byFigure(sort));
  });
  protected readonly pageCount = computed(() =>
    Math.max(1, Math.ceil(this.sorted().length / ROWS_PER_PAGE)),
  );
  /** Kept when the projects or the sort change, unless that page no longer exists. */
  protected readonly page = linkedSignal<number, number>({
    source: this.pageCount,
    computation: (count, previous) => Math.min(previous?.value ?? 0, count - 1),
  });
  /** Which way the last page turn went, for the slide-in. */
  protected readonly direction = linkedSignal<number, 'next' | 'previous'>({
    source: this.page,
    computation: (page, previous) => (previous && page < previous.source ? 'previous' : 'next'),
  });
  protected readonly rows = computed(() => {
    const start = this.page() * ROWS_PER_PAGE;
    return this.sorted().slice(start, start + ROWS_PER_PAGE);
  });
  /** Empty slots that keep the last page as tall as the others. */
  protected readonly fillers = computed(() =>
    this.pageCount() > 1 ? Array.from({ length: ROWS_PER_PAGE - this.rows().length }) : [],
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
