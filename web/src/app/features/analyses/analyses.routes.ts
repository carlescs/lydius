import { Routes } from '@angular/router';
import { AnalysisPageComponent } from './components/analysis-page/analysis-page.component';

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
];
