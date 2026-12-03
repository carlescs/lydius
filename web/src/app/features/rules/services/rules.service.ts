import { httpResource } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { ApiService } from '../../../services/api.service';
import { RuleDefinition } from '../models/rule.model';

/** The rules a scan runs. Projects turn them off in their settings (`ProjectsService.update`). */
@Injectable({ providedIn: 'root' })
export class RulesService {
  private readonly api = inject(ApiService);

  /** Every built-in rule. Call from an injection context. */
  rules() {
    return httpResource<RuleDefinition[]>(() => this.api.url('/rules'), { defaultValue: [] });
  }
}
