import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { clickDialogButton } from '../../../../testing/dialogs';
import { ProjectDetail } from '../../models/project.model';
import { ProjectSettingsPageComponent } from './project-settings-page.component';

describe('ProjectSettingsPageComponent', () => {
  let http: HttpTestingController;

  const detail: ProjectDetail = {
    id: 'p1',
    name: 'alpha',
    repoUrl: null,
    mainBranch: 'main',
    createdAt: '2026-01-01T00:00:00Z',
    branches: [],
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [ProjectSettingsPageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    vi.restoreAllMocks();
  });

  async function render(): Promise<ComponentFixture<ProjectSettingsPageComponent>> {
    const fixture = TestBed.createComponent(ProjectSettingsPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/projects/p1').flush(detail);
    await fixture.whenStable();
    return fixture;
  }

  it('shows the settings with ways back to the projects and to the project', async () => {
    const fixture = await render();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('h2')?.textContent).toContain('alpha');
    const links = [...element.querySelectorAll('.breadcrumb a')].map((a) => a.getAttribute('href'));
    expect(links).toEqual(['/settings/projects']);
    const view = [...element.querySelectorAll('a')].find((a) => a.textContent?.includes('View'));
    expect(view?.getAttribute('href')).toBe('/projects/p1');
    expect(element.querySelector('app-project-settings')).toBeTruthy();
  });

  it('reloads the project after saving', async () => {
    const fixture = await render();
    const element = fixture.nativeElement as HTMLElement;

    const name = element.querySelector<HTMLInputElement>('input[formControlName="name"]')!;
    name.value = 'beta';
    name.dispatchEvent(new Event('input'));
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    http
      .expectOne('/api/admin/projects/p1')
      .flush({ id: 'p1', name: 'beta', repoUrl: null, mainBranch: 'main' });
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();

    http.expectOne('/api/projects/p1').flush({ ...detail, name: 'beta' });
    await fixture.whenStable();
    expect(element.querySelector('h2')?.textContent).toContain('beta');
  });

  it('goes back to the projects once the project is deleted', async () => {
    const fixture = await render();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    [...(fixture.nativeElement as HTMLElement).querySelectorAll('button')]
      .find((b) => b.textContent?.includes('Delete'))!
      .click();
    await clickDialogButton('Delete project');
    http.expectOne('/api/admin/projects/p1').flush(null, { status: 204, statusText: 'No Content' });
    await new Promise((resolve) => setTimeout(resolve));

    expect(navigate).toHaveBeenCalledWith('/settings/projects');
  });
});
