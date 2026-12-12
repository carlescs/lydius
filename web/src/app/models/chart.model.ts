import { SEVERITIES, Severity } from './analysis.model';

/**
 * One series of a chart. Classes are Tailwind utilities written out in full (so Tailwind finds
 * them): `fill` colours the SVG marks, `swatch` the legend's key.
 */
export interface ChartSeries {
  readonly key: string;
  readonly label: string;
  readonly fill: string;
  readonly swatch: string;
}

/** One column of a column chart; `values` by series key, stacked in series order. */
export interface ColumnDatum {
  readonly key: string;
  /** Short label under the axis, e.g. a date. */
  readonly label: string;
  /** Heading of the tooltip and of the table row. */
  readonly title: string;
  readonly values: Readonly<Record<string, number>>;
  /** Extra line in the tooltip, e.g. the quality gate. */
  readonly note?: string;
  /** Router link the column opens when clicked (or Enter while it is active). */
  readonly link?: readonly unknown[];
}

/** One point of a line chart, in order along the x axis. */
export interface LineDatum {
  readonly key: string;
  readonly label: string;
  readonly title: string;
  readonly value: number;
  /** Extra line in the tooltip, e.g. the commit. */
  readonly note?: string;
  /** Router link the point opens when clicked (or Enter while it is active). */
  readonly link?: readonly unknown[];
}

/** One part of a segmented bar (a whole split into parts). */
export interface BarPart {
  readonly key: string;
  readonly label: string;
  readonly value: number;
  /** Background of the part, e.g. `bg-severity-high`. */
  readonly fill: string;
  /** Text printed inside the part: white or near-black, by the fill's lightness. */
  readonly ink: string;
}

/** Severities as chart series, most severe first. */
export const SEVERITY_SERIES: Readonly<Record<Severity, ChartSeries>> = {
  Critical: {
    key: 'Critical',
    label: 'Critical',
    fill: 'fill-severity-critical',
    swatch: 'bg-severity-critical',
  },
  High: { key: 'High', label: 'High', fill: 'fill-severity-high', swatch: 'bg-severity-high' },
  Medium: {
    key: 'Medium',
    label: 'Medium',
    fill: 'fill-severity-medium',
    swatch: 'bg-severity-medium',
  },
  Low: { key: 'Low', label: 'Low', fill: 'fill-severity-low', swatch: 'bg-severity-low' },
  Info: { key: 'Info', label: 'Info', fill: 'fill-severity-info', swatch: 'bg-severity-info' },
};

/** Text inside a severity's fill: the same as the severity badges. */
export const SEVERITY_INK: Readonly<Record<Severity, string>> = {
  Critical: 'text-white',
  High: 'text-white',
  Medium: 'text-[#1b1e28]',
  Low: 'text-white',
  Info: 'text-white',
};

/** Counts per severity as the parts of a segmented bar, most severe first. */
export function severityParts(
  counts: readonly { readonly severity: Severity; readonly count: number }[],
): BarPart[] {
  return SEVERITIES.map((severity) => ({
    key: severity,
    label: severity,
    value: counts.find((c) => c.severity === severity)?.count ?? 0,
    fill: SEVERITY_SERIES[severity].swatch,
    ink: SEVERITY_INK[severity],
  }));
}
