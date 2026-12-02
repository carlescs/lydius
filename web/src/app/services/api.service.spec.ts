import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_BASE_URL, ApiService } from './api.service';

describe('ApiService', () => {
  function setup(baseUrl?: string) {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        ...(baseUrl ? [{ provide: API_BASE_URL, useValue: baseUrl }] : []),
      ],
    });
    return {
      api: TestBed.inject(ApiService),
      http: TestBed.inject(HttpTestingController),
    };
  }

  it('builds URLs under /api by default', () => {
    const { api } = setup();

    expect(api.url('/projects')).toBe('/api/projects');
    expect(api.url('projects')).toBe('/api/projects');
  });

  it('joins a custom base URL without duplicate slashes', () => {
    const { api } = setup('https://lydius.example/api/');

    expect(api.url('/info')).toBe('https://lydius.example/api/info');
  });

  it('issues GET requests against the API', () => {
    const { api, http } = setup();
    let result: unknown;

    api.get<{ name: string }>('/info').subscribe((value) => (result = value));
    http.expectOne('/api/info').flush({ name: 'Lydius' });

    expect(result).toEqual({ name: 'Lydius' });
    http.verify();
  });
});
