import { httpResource } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { ApiService } from '../../../services/api.service';
import { Project } from '../models/project.model';

@Injectable({ providedIn: 'root' })
export class ProjectsService {
  private readonly api = inject(ApiService);

  /** All projects, ordered by name. Exposes `value()`, `isLoading()`, `error()` and `reload()`. */
  readonly projects = httpResource<Project[]>(() => this.api.url('/projects'), {
    defaultValue: [],
  });
}
