import { ArchitectureMetricsSummary } from '../../../models/analysis.model';

export type ArchitectureTypeSort = 'Coupling' | 'Afferent' | 'Instability' | 'Cohesion' | 'Name';

/** The diagram on show (`?view=`), the dependency graph by default. */
export type ArchitectureView = 'graph' | 'map' | 'main-sequence' | 'treemap';
/** What the dependency graph draws (`?level=`), modules by default. */
export type ArchitectureLevel = 'modules' | 'types';

/**
 * The architecture tab's query string (ADR 0006): `q` and `language` filter the diagrams and the tables alike; `view`,
 * `level`, `node` (the selected module name or type key) and `cycles` (only what is in a dependency cycle) are the
 * diagrams' own (ADR 0071). `modules=all` lists every module in the table.
 */
export interface ArchitectureFilter {
  readonly q?: string;
  readonly language?: string;
  readonly sort: ArchitectureTypeSort;
  readonly page: number;
  readonly view?: ArchitectureView;
  readonly level?: ArchitectureLevel;
  readonly node?: string;
  readonly cycles?: boolean;
  /** Every module in the modules table, instead of the ones furthest from the main sequence (ADR 0085). */
  readonly allModules?: boolean;
}

/** Modules or types that depend on each other, directly or through one another (ADR 0071). */
export interface DependencyCycle {
  readonly language: string;
  /** Module names or type keys (`Namespace::Name`), sorted. */
  readonly members: readonly string[];
}

/** The project's `{language}/high-coupling` and `{language}/low-cohesion` maximums (ADR 0071). */
export interface ArchitectureLimits {
  readonly language: string;
  readonly maxCoupling: number;
  readonly maxLcom4: number;
}

export interface ModuleMetrics {
  readonly name: string;
  readonly language: string;
  readonly typeCount: number;
  readonly abstractTypeCount: number;
  readonly afferentCoupling: number;
  readonly efferentCoupling: number;
  readonly instability: number;
  readonly abstractness: number;
  readonly distance: number;
}

export interface TypeMetrics {
  readonly name: string;
  readonly namespace: string;
  readonly filePath: string;
  readonly line: number;
  readonly language: string;
  readonly kind: string;
  readonly methodCount: number;
  readonly fieldCount: number;
  readonly afferentCoupling: number;
  readonly efferentCoupling: number;
  readonly instability: number;
  readonly lcom4: number;
}

export interface ArchitectureEdge {
  readonly source: string;
  readonly target: string;
  readonly language: string;
  readonly weight: number;
}

export interface ArchitectureMetricsResponse {
  readonly summary: ArchitectureMetricsSummary | null;
  readonly modules: readonly ModuleMetrics[];
  readonly types: readonly TypeMetrics[];
  readonly totalTypes: number;
  readonly page: number;
  readonly pageSize: number;
  readonly moduleCycles: readonly DependencyCycle[];
  readonly typeCycles: readonly DependencyCycle[];
  readonly limits: readonly ArchitectureLimits[];
}

export interface ArchitectureGraphResponse {
  readonly summary: ArchitectureMetricsSummary | null;
  readonly modules: readonly ModuleMetrics[];
  readonly types: readonly TypeMetrics[];
  readonly moduleEdges: readonly ArchitectureEdge[];
  readonly typeEdges: readonly ArchitectureEdge[];
  readonly moduleCycles: readonly DependencyCycle[];
  readonly typeCycles: readonly DependencyCycle[];
  readonly limits: readonly ArchitectureLimits[];
}
