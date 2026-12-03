import { httpResource } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiService } from '../../../services/api.service';
import { CreateUserRequest, UserSummary } from '../models/user.model';

/** User management under `/api/admin/users`; admins only. */
@Injectable({ providedIn: 'root' })
export class UsersService {
  private readonly api = inject(ApiService);

  /** All users, ordered by name. Call from an injection context. */
  users() {
    return httpResource<UserSummary[]>(() => this.api.url('/admin/users'), { defaultValue: [] });
  }

  create(request: CreateUserRequest): Promise<UserSummary> {
    return firstValueFrom(this.api.post<UserSummary>('/admin/users', request));
  }

  setAdmin(id: string, isAdmin: boolean): Promise<UserSummary> {
    return firstValueFrom(this.api.patch<UserSummary>(`/admin/users/${id}`, { isAdmin }));
  }

  setPassword(id: string, password: string): Promise<void> {
    return firstValueFrom(this.api.post<void>(`/admin/users/${id}/password`, { password }));
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.api.delete<void>(`/admin/users/${id}`));
  }
}
