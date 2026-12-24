import { Title } from '@angular/platform-browser';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { SidebarService } from '../../../../services/sidebar.service';
import { UnsavedChangesService } from '../../../../services/unsaved-changes.service';
import { clickDialogButton } from '../../../../testing/dialogs';
import { ruleDefinitions } from '../../../../testing/fixtures';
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
    ruleStates: {},
    ruleSettings: {},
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

  async function render(tab?: string): Promise<ComponentFixture<ProjectSettingsPageComponent>> {
    const fixture = TestBed.createComponent(ProjectSettingsPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    // The router binds undefined where the route has no section.
    fixture.componentRef.setInput('section', tab);
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/projects/p1').flush(detail);
    if (tab === 'rules') {
      // The rules tab loads the catalog once the project is shown.
      await new Promise((resolve) => setTimeout(resolve));
      fixture.detectChanges();
      TestBed.tick();
      http.expectOne('/api/rules').flush(ruleDefinitions());
    }
    await fixture.whenStable();
    return fixture;
  }

  it('shows the settings with ways back to the projects and to the project', async () => {
    const fixture = await render();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('h1')?.textContent).toBe('General');
    expect(element.querySelector('.breadcrumb')?.textContent).toContain('alpha');
    const links = [...element.querySelectorAll('.breadcrumb a')].map((a) => a.getAttribute('href'));
    expect(links).toEqual(['/settings', '/settings/projects', '/settings/projects/p1']);
    const view = [...element.querySelectorAll('a')].find((a) => a.textContent?.includes('View'));
    expect(view?.getAttribute('href')).toBe('/projects/p1');
    expect(element.querySelector('app-project-settings')).toBeTruthy();
  });

  it("opens General by default and names the project's settings menu", async () => {
    const setTitle = vi.spyOn(TestBed.inject(SidebarService), 'setTitle');
    const fixture = await render();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('nav:not([aria-label="Breadcrumb"])')).toBeNull();
    expect(setTitle).toHaveBeenCalledWith('/settings/projects/p1', 'alpha');
    expect(element.querySelector('app-project-settings')).toBeTruthy();
    expect(element.querySelector('app-project-rules')).toBeNull();
    expect(element.querySelector('app-project-quality-gate')).toBeNull();
  });

  it('shows the project rules in the Rules section', async () => {
    const fixture = await render('rules');
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('app-project-settings')).toBeNull();
    expect(element.querySelectorAll('app-project-rules select[data-rule]')).toHaveLength(6);
    expect(TestBed.inject(Title).getTitle()).toBe('Rules · alpha · Lydius');
  });

  it('shows the project quality gate in the Quality gate section', async () => {
    const fixture = await render('quality-gate');
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('app-project-settings')).toBeNull();
    expect(element.querySelector('app-project-quality-gate')).toBeTruthy();
    expect(TestBed.inject(Title).getTitle()).toBe('Quality gate · alpha · Lydius');
  });

  it('has unsaved changes while a field is edited, until the project is deleted', async () => {
    const fixture = await render();
    const element = fixture.nativeElement as HTMLElement;
    const unsaved = TestBed.inject(UnsavedChangesService);
    expect(unsaved.hasChanges()).toBe(false);

    const name = element.querySelector<HTMLInputElement>('input[formControlName="name"]')!;
    name.value = 'beta';
    name.dispatchEvent(new Event('input'));
    expect(unsaved.hasChanges()).toBe(true);

    vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Delete'))!.click();
    await clickDialogButton('Delete project');
    http.expectOne('/api/admin/projects/p1').flush(null);
    await fixture.whenStable();
    expect(unsaved.hasChanges()).toBe(false);
  });

  it('says when the project does not exist', async () => {
    const fixture = TestBed.createComponent(ProjectSettingsPageComponent);
    fixture.componentRef.setInput('projectId', 'gone');
    fixture.componentRef.setInput('section', undefined);
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/projects/gone').flush('', { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('h1')?.textContent).toBe('Project not found');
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
    expect(element.querySelector('.breadcrumb')?.textContent).toContain('beta');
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
