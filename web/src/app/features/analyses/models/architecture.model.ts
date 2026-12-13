import { ArchitectureMetricsSummary } from '../../../models/analysis.model';

export type ArchitectureTypeSort = 'Coupling' | 'Afferent' | 'Instability' | 'Cohesion' | 'Name';

export interface ArchitectureFilter {
  readonly q?: string;
  readonly language?: string;
  readonly sort: ArchitectureTypeSort;
  readonly page: number;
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

export interface ArchitectureMetricsResponse {
  readonly summary: ArchitectureMetricsSummary | null;
  readonly modules: readonly ModuleMetrics[];
  readonly types: readonly TypeMetrics[];
  readonly totalTypes: number;
  readonly page: number;
  readonly pageSize: number;
}
