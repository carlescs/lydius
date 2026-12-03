import { HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CurrentUser } from '../models/session.model';
import { AuthService } from '../services/auth.service';

/** Loads the session as `user` (signed out with `null`), answering `GET /api/auth/session`. */
export async function loadSession(
  http: HttpTestingController,
  user: CurrentUser | null,
): Promise<void> {
  const session = TestBed.inject(AuthService).session();
  http.expectOne('/api/auth/session').flush({ user, setupRequired: false });
  await session;
}
