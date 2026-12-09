import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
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
    disabledRules: [],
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
    fixture.componentRef.setInput('tab', tab);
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

    expect(element.querySelector('h2')?.textContent).toContain('alpha');
    const links = [...element.querySelectorAll('.breadcrumb a')].map((a) => a.getAttribute('href'));
    expect(links).toEqual(['/settings/projects']);
    const view = [...element.querySelectorAll('a')].find((a) => a.textContent?.includes('View'));
    expect(view?.getAttribute('href')).toBe('/projects/p1');
    expect(element.querySelector('app-project-settings')).toBeTruthy();
  });

  it('opens the General tab by default and links to Rules and Quality gate tabs', async () => {
    const fixture = await render();
    const element = fixture.nativeElement as HTMLElement;

    const tabs = [...element.querySelectorAll('nav[aria-label="Project settings"] a')];
    expect(tabs.map((a) => a.textContent?.trim())).toEqual(['General', 'Rules', 'Quality gate']);
    expect(tabs.map((a) => a.getAttribute('aria-current'))).toEqual(['page', null, null]);
    expect(tabs[1].getAttribute('href')).toBe('/?tab=rules');
    expect(tabs[2].getAttribute('href')).toBe('/?tab=quality-gate');
    expect(element.querySelector('app-project-settings')).toBeTruthy();
    expect(element.querySelector('app-project-rules')).toBeNull();
    expect(element.querySelector('app-project-quality-gate')).toBeNull();
  });

  it('shows the project rules on the Rules tab', async () => {
    const fixture = await render('rules');
    const element = fixture.nativeElement as HTMLElement;

    const tabs = [...element.querySelectorAll('nav[aria-label="Project settings"] a')];
    expect(tabs.map((a) => a.getAttribute('aria-current'))).toEqual([null, 'page', null]);
    expect(element.querySelector('app-project-settings')).toBeNull();
    expect(element.querySelectorAll('app-project-rules input[type="checkbox"]').length).toBe(6);
  });

  it('shows the project quality gate on the Quality gate tab', async () => {
    const fixture = await render('quality-gate');
    const element = fixture.nativeElement as HTMLElement;

    const tabs = [...element.querySelectorAll('nav[aria-label="Project settings"] a')];
    expect(tabs.map((a) => a.getAttribute('aria-current'))).toEqual([null, null, 'page']);
    expect(element.querySelector('app-project-settings')).toBeNull();
    expect(element.querySelector('app-project-quality-gate')).toBeTruthy();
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
