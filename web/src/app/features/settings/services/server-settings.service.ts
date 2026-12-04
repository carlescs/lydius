import { httpResource } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiService } from '../../../services/api.service';
import { ServerSettings } from '../models/server-settings.model';

/** Server-wide settings, under `/api/admin/settings` (admins only). */
@Injectable({ providedIn: 'root' })
export class ServerSettingsService {
  private readonly api = inject(ApiService);

  /** The current settings. Call from an injection context. */
  settings() {
    return httpResource<ServerSettings>(() => this.api.url('/admin/settings'));
  }

  /** Changes the settings given; the answer has all of them. */
  update(changes: Partial<ServerSettings>): Promise<ServerSettings> {
    return firstValueFrom(this.api.patch<ServerSettings>('/admin/settings', changes));
  }
}
