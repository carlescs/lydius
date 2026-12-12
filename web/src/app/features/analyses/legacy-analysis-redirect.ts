import { inject } from '@angular/core';
import { ActivatedRouteSnapshot, CanActivateFn, Router } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { ApiService } from '../../services/api.service';
import { AnalysisDetail } from './models/analysis-detail.model';

/**
 * Old `/analyses/:analysisId/...` links (bookmarks, notifications, CI comments) carry no project:
 * look it up and move to the same page under `/projects/:projectId/analyses`, keeping the query.
 * An unknown analysis falls through to the route's not-found page.
 */
export const legacyAnalysisRedirect: CanActivateFn = (route: ActivatedRouteSnapshot) => {
  const router = inject(Router);
  const analysisId = route.paramMap.get('analysisId')!;
  const findingId = route.paramMap.get('findingId');
  const kind = route.data['detail'] as 'findings' | 'fixed' | undefined;
  return inject(ApiService)
    .get<AnalysisDetail>(`/analyses/${encodeURIComponent(analysisId)}`)
    .pipe(
      map((detail) =>
        router.createUrlTree(
          [
            '/projects',
            detail.projectId,
            'analyses',
            analysisId,
            ...(kind && findingId ? [kind, findingId] : []),
          ],
          { queryParams: route.queryParams },
        ),
      ),
      catchError(() => of(true)),
    );
};
