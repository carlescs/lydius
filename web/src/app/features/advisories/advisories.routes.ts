import { Routes } from '@angular/router';
import { AdvisoriesPageComponent } from './components/advisories-page/advisories-page.component';
import { AdvisoryDetailPageComponent } from './components/advisory-detail-page/advisory-detail-page.component';

/** `/advisories`: every synced OSV advisory (CVE/GHSA), and `/advisories/:id` its detail. */
export const ADVISORIES_ROUTES: Routes = [
  { path: '', component: AdvisoriesPageComponent, title: 'Advisories · Lydius' },
  {
    path: ':id',
    component: AdvisoryDetailPageComponent,
    title: 'Advisory · Lydius',
  },
];
