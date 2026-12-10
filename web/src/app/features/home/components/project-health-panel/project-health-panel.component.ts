import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { compactNumber } from '../../../../components/charts/chart-scale';
import { SegmentedBarComponent } from '../../../../components/charts/segmented-bar/segmented-bar.component';
import { Severity } from '../../../../models/analysis.model';
import { BarPart, severityParts } from '../../../../models/chart.model';
import { ProjectHealth, SeverityCount } from '../../models/overview.model';

/** Rows shown before "Show all". */
export const ROWS_COLLAPSED = 8;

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
        : '✓ Nothing open',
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
 * long lists show the first eight rows until expanded.
 */
@Component({
  selector: 'app-project-health-panel',
  imports: [RouterLink, SegmentedBarComponent],
  templateUrl: './project-health-panel.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex flex-col gap-3' },
})
export class ProjectHealthPanelComponent {
  readonly projects = input.required<readonly ProjectHealth[]>();

  protected readonly sorts = PANEL_SORTS;
  protected readonly sort = signal<PanelSort>('issues');
  protected readonly expanded = signal(false);

  private readonly sorted = computed(() => {
    const rows = this.projects().map(row);
    const sort = this.sort();
    return rows.sort(sort === 'name' ? (a, b) => a.name.localeCompare(b.name) : byFigure(sort));
  });
  protected readonly total = computed(() => this.sorted().length);
  protected readonly collapsible = computed(() => this.total() > ROWS_COLLAPSED);
  protected readonly rows = computed(() =>
    this.expanded() ? this.sorted() : this.sorted().slice(0, ROWS_COLLAPSED),
  );
}
