import { httpResource } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { ServerInfo } from '../models/server-info.model';
import { ApiService } from './api.service';

/** Name and version of the connected Lydius server, as a signal-based resource. */
@Injectable({ providedIn: 'root' })
export class ServerInfoService {
  private readonly api = inject(ApiService);

  readonly info = httpResource<ServerInfo>(() => this.api.url('/info'));
}
