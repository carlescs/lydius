import { Routes } from '@angular/router';
import { AnalysisPageComponent } from './components/analysis-page/analysis-page.component';

/**
 * An analysis and its details, mounted at `/projects/:projectId/analyses` so they stay inside the
 * project: the project's menu stays in the sidebar (ADR 0059).
 */
export const ANALYSES_ROUTES: Routes = [
  { path: ':analysisId', component: AnalysisPageComponent, title: 'Analysis · Lydius' },
  {
    // Lazy, so Monaco (pulled in by the code viewer) stays out of the analysis page's chunk.
    path: ':analysisId/findings/:findingId',
    loadComponent: () =>
      import('./components/finding-page/finding-page.component').then(
        (m) => m.FindingPageComponent,
      ),
    title: 'Finding · Lydius',
  },
  {
    path: ':analysisId/fixed/:findingId',
    loadComponent: () =>
      import('./components/fixed-finding-page/fixed-finding-page.component').then(
        (m) => m.FixedFindingPageComponent,
      ),
    title: 'Fixed issue · Lydius',
  },
];
