import { Routes } from '@angular/router';
import { unsavedChangesGuard } from '../../guards/unsaved-changes.guard';
import { RulesPageComponent } from './components/rules-page/rules-page.component';

/** `/settings/rules`; the settings already admit admins only. */
export const RULES_ROUTES: Routes = [
  {
    path: '',
    component: RulesPageComponent,
    canDeactivate: [unsavedChangesGuard],
    title: 'Rules · Settings · Lydius',
  },
];
