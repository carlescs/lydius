import { httpResource } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiService } from '../../../services/api.service';
import { AccessTokens, CreatedAccessToken } from '../models/access-token.model';

/** The signed-in user's personal access tokens, under `/api/auth/tokens` (ADR 0031). */
@Injectable({ providedIn: 'root' })
export class AccessTokensService {
  private readonly api = inject(ApiService);

  /** Whether MCP is on, its address and the user's tokens. Call from an injection context. */
  tokens() {
    return httpResource<AccessTokens>(() => this.api.url('/auth/tokens'));
  }

  /** Makes a token; its value is in the answer only. */
  create(name: string, expiresInDays: number | null): Promise<CreatedAccessToken> {
    return firstValueFrom(
      this.api.post<CreatedAccessToken>('/auth/tokens', { name, expiresInDays }),
    );
  }

  /** Revokes a token: assistants using it lose access at once. */
  revoke(id: string): Promise<void> {
    return firstValueFrom(this.api.delete<void>(`/auth/tokens/${encodeURIComponent(id)}`));
  }
}
