import { Routes } from '@angular/router';
import { NotFoundComponent } from '../../components/not-found/not-found.component';
import { legacyAnalysisRedirect } from './legacy-analysis-redirect';

/** `/analyses/...`, before analyses moved under their project; each redirects once the project is known. */
export const LEGACY_ANALYSES_ROUTES: Routes = [
  { path: ':analysisId', component: NotFoundComponent, canActivate: [legacyAnalysisRedirect] },
  {
    path: ':analysisId/findings/:findingId',
    component: NotFoundComponent,
    data: { detail: 'findings' },
    canActivate: [legacyAnalysisRedirect],
  },
  {
    path: ':analysisId/fixed/:findingId',
    component: NotFoundComponent,
    data: { detail: 'fixed' },
    canActivate: [legacyAnalysisRedirect],
  },
];
