import { httpResource } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiService } from '../../../services/api.service';
import { PluginList } from '../models/plugin.model';
import { RuleDefinition } from '../models/rule.model';

/**
 * The rules a scan runs, as the plugins describe them (ADR 0040). Projects turn them off and set their
 * parameters in their settings (`ProjectsService.update`).
 */
@Injectable({ providedIn: 'root' })
export class RulesService {
  private readonly api = inject(ApiService);

  /** Every rule of the loaded plugins, plus the built-in dependency advisories. Call from an injection context. */
  rules() {
    return httpResource<RuleDefinition[]>(() => this.api.url('/rules'), { defaultValue: [] });
  }

  /** The loaded plugins and the ones left out (admins). Call from an injection context. */
  plugins() {
    return httpResource<PluginList>(() => this.api.url('/admin/plugins'));
  }

  /** Reads the server's plugins folder again. */
  reloadPlugins(): Promise<PluginList> {
    return firstValueFrom(this.api.post<PluginList>('/admin/plugins/reload', null));
  }
}
