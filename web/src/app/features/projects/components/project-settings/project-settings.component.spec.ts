import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { clickDialogButton, hasOpenDialog, openDialog } from '../../../../testing/dialogs';
import { ProjectDetail } from '../../models/project.model';
import { ProjectSettingsComponent } from './project-settings.component';

describe('ProjectSettingsComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<ProjectSettingsComponent>;
  let element: HTMLElement;

  const project: ProjectDetail = {
    id: 'p1',
    name: 'alpha',
    repoUrl: 'https://github.com/acme/alpha',
    mainBranch: 'main',
    createdAt: '2026-01-01T00:00:00Z',
    branches: [],
    disabledRules: [],
    maxCyclomaticComplexity: 15,
  };

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [ProjectSettingsComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ProjectSettingsComponent);
    fixture.componentRef.setInput('project', project);
    element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  });

  afterEach(() => {
    http.verify();
    vi.restoreAllMocks();
  });

  async function settle(): Promise<void> {
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();
  }

  function input(name: string): HTMLInputElement {
    return element.querySelector<HTMLInputElement>(`input[formControlName="${name}"]`)!;
  }

  function button(text: string): HTMLButtonElement {
    return [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(text))!;
  }

  it('fills the form from the project and saves changes', async () => {
    const saved = vi.fn();
    fixture.componentInstance.saved.subscribe(saved);
    expect(input('name').value).toBe('alpha');
    expect(input('repoUrl').value).toBe('https://github.com/acme/alpha');

    input('mainBranch').value = ' develop ';
    input('mainBranch').dispatchEvent(new Event('input'));
    input('repoUrl').value = '';
    input('repoUrl').dispatchEvent(new Event('input'));
    element.querySelector('form')!.dispatchEvent(new Event('submit'));

    const request = http.expectOne('/api/admin/projects/p1');
    expect(request.request.method).toBe('PATCH');
    expect(request.request.body).toEqual({ name: 'alpha', repoUrl: '', mainBranch: 'develop' });
    request.flush({ id: 'p1', name: 'alpha', repoUrl: null, mainBranch: 'develop' });
    await settle();

    expect(saved).toHaveBeenCalled();
    expect(element.querySelector('[role="status"]')?.textContent).toContain('Settings saved');
  });

  it('shows API errors', async () => {
    input('name').value = 'beta';
    input('name').dispatchEvent(new Event('input'));
    element.querySelector('form')!.dispatchEvent(new Event('submit'));

    http
      .expectOne('/api/admin/projects/p1')
      .flush(
        { detail: "A project named 'beta' already exists." },
        { status: 409, statusText: 'Conflict' },
      );
    await settle();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('already exists');
  });

  it('issues a new token after confirmation and shows it once', async () => {
    button('Issue new token').click();
    expect((await openDialog()).getAttribute('role')).toBe('alertdialog');
    await clickDialogButton('Cancel');
    http.expectNone('/api/admin/projects/p1/token');

    button('Issue new token').click();
    await clickDialogButton('Issue new token');
    const request = http.expectOne('/api/admin/projects/p1/token');
    expect(request.request.method).toBe('POST');
    request.flush({ id: 'p1', name: 'alpha', mainBranch: 'main', token: 'new-token-value' });
    await settle();

    const shown = (await openDialog()).querySelector<HTMLInputElement>(
      'input[aria-label="CI token"]',
    );
    expect(shown?.value).toBe('new-token-value');

    await clickDialogButton('Done');
    expect(await hasOpenDialog()).toBe(false);
  });

  it('deletes after confirmation', async () => {
    const deleted = vi.fn();
    fixture.componentInstance.deleted.subscribe(deleted);

    button('Delete project').click();
    await clickDialogButton('Delete project');
    const request = http.expectOne('/api/admin/projects/p1');
    expect(request.request.method).toBe('DELETE');
    request.flush(null, { status: 204, statusText: 'No Content' });
    await settle();

    expect(deleted).toHaveBeenCalled();
  });

  it('saves and clears the active branch window override only when modified', async () => {
    input('activeBranchWindowDays').value = '7';
    input('activeBranchWindowDays').dispatchEvent(new Event('input'));
    element.querySelector('form')!.dispatchEvent(new Event('submit'));

    const setRequest = http.expectOne('/api/admin/projects/p1');
    expect(setRequest.request.body).toEqual({
      name: 'alpha',
      repoUrl: 'https://github.com/acme/alpha',
      mainBranch: 'main',
      activeBranchWindowDays: 7,
    });
    setRequest.flush({
      id: 'p1',
      name: 'alpha',
      repoUrl: 'https://github.com/acme/alpha',
      mainBranch: 'main',
      disabledRules: [],
      maxCyclomaticComplexity: 15,
      activeBranchWindowDays: 7,
    });
    await settle();

    input('activeBranchWindowDays').value = '';
    input('activeBranchWindowDays').dispatchEvent(new Event('input'));
    element.querySelector('form')!.dispatchEvent(new Event('submit'));

    const clearRequest = http.expectOne('/api/admin/projects/p1');
    expect(clearRequest.request.body).toEqual({
      name: 'alpha',
      repoUrl: 'https://github.com/acme/alpha',
      mainBranch: 'main',
      clearActiveBranchWindowDays: true,
    });
    clearRequest.flush({
      id: 'p1',
      name: 'alpha',
      repoUrl: 'https://github.com/acme/alpha',
      mainBranch: 'main',
      disabledRules: [],
      maxCyclomaticComplexity: 15,
      activeBranchWindowDays: null,
    });
    await settle();
  });
});
