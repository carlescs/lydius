import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ServerSettingsPageComponent } from './server-settings-page.component';
import { toastMessages } from '../../../../testing/toasts';

describe('ServerSettingsPageComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<ServerSettingsPageComponent>;
  let element: HTMLElement;

  async function render(
    mcpEnabled: boolean,
    activeBranchWindowDays = 30,
    analysisRetentionDays = 90,
  ): Promise<HTMLInputElement> {
    fixture = TestBed.createComponent(ServerSettingsPageComponent);
    element = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    TestBed.tick();
    http
      .expectOne('/api/admin/settings')
      .flush({ mcpEnabled, activeBranchWindowDays, analysisRetentionDays });
    await fixture.whenStable();
    return element.querySelector<HTMLInputElement>('input[type="checkbox"]')!;
  }

  async function settle(): Promise<void> {
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    await fixture.whenStable();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [ServerSettingsPageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('turns MCP on', async () => {
    const checkbox = await render(false);
    expect(checkbox.checked).toBe(false);

    checkbox.click();
    await settle();
    const save = http.expectOne({ method: 'PATCH', url: '/api/admin/settings' });
    expect(save.request.body).toEqual({ mcpEnabled: true });
    save.flush({ mcpEnabled: true, activeBranchWindowDays: 30, analysisRetentionDays: 90 });
    await settle();

    expect(checkbox.checked).toBe(true);
    expect(toastMessages()).toContain('MCP is on');
  });

  it('turns MCP off and says what happens to the tokens', async () => {
    const checkbox = await render(true);

    checkbox.click();
    await settle();
    http
      .expectOne({ method: 'PATCH', url: '/api/admin/settings' })
      .flush({ mcpEnabled: false, activeBranchWindowDays: 30, analysisRetentionDays: 90 });
    await settle();

    expect(toastMessages()).toContain('stop working');
  });

  it('puts the switch back when saving fails', async () => {
    const checkbox = await render(false);

    checkbox.click();
    await settle();
    http
      .expectOne({ method: 'PATCH', url: '/api/admin/settings' })
      .flush(null, { status: 500, statusText: 'Server Error' });
    await settle();

    expect(checkbox.checked).toBe(false);
    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Could not save');
  });

  it('saves and validates the active branch and merge request window', async () => {
    await render(false, 30, 90);
    const input = element.querySelector<HTMLInputElement>('input[type="number"]')!;
    const form = input.closest('form')!;
    expect(input.value).toBe('30');

    input.value = '-1';
    input.dispatchEvent(new Event('input'));
    form.dispatchEvent(new Event('submit'));
    fixture.detectChanges();
    http.expectNone({ method: 'PATCH', url: '/api/admin/settings' });
    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'whole number between 0',
    );

    input.value = '14';
    input.dispatchEvent(new Event('input'));
    form.dispatchEvent(new Event('submit'));
    await settle();

    const save = http.expectOne({ method: 'PATCH', url: '/api/admin/settings' });
    expect(save.request.body).toEqual({ activeBranchWindowDays: 14 });
    save.flush({ mcpEnabled: false, activeBranchWindowDays: 14, analysisRetentionDays: 90 });
    await settle();

    expect(toastMessages()).toContain('last 14 day(s) by default');
  });

  it('saves and validates the analysis retention days', async () => {
    await render(false, 30, 90);
    const input = element.querySelector<HTMLInputElement>('input[name="analysisRetentionDays"]')!;
    const form = input.closest('form')!;
    expect(input.value).toBe('90');

    input.value = '-1';
    input.dispatchEvent(new Event('input'));
    form.dispatchEvent(new Event('submit'));
    fixture.detectChanges();
    http.expectNone({ method: 'PATCH', url: '/api/admin/settings' });
    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'whole number between 0',
    );

    input.value = '180';
    input.dispatchEvent(new Event('input'));
    form.dispatchEvent(new Event('submit'));
    await settle();

    const save = http.expectOne({ method: 'PATCH', url: '/api/admin/settings' });
    expect(save.request.body).toEqual({ analysisRetentionDays: 180 });
    save.flush({ mcpEnabled: false, activeBranchWindowDays: 30, analysisRetentionDays: 180 });
    await settle();

    expect(toastMessages()).toContain('older than 180 day(s)');
  });

  it('saves branch cleanup rules', async () => {
    await render(false);
    const add = [...element.querySelectorAll('button')].find((b) =>
      b.textContent?.includes('Add rule'),
    )!;
    add.click();
    await settle();

    const pattern = element.querySelector<HTMLInputElement>('input[aria-label="Branch pattern"]')!;
    const days = element.querySelector<HTMLInputElement>(
      'input[aria-label="Days without an analysis"]',
    )!;
    pattern.value = ' claude/* ';
    pattern.dispatchEvent(new Event('input'));
    await settle();
    days.value = '7';
    days.dispatchEvent(new Event('input'));
    await settle();

    [...element.querySelectorAll('button')]
      .find((b) => b.textContent?.includes('Save rules'))!
      .click();
    await settle();

    const save = http.expectOne({ method: 'PATCH', url: '/api/admin/settings' });
    expect(save.request.body).toEqual({ branchRetentionRules: [{ pattern: 'claude/*', days: 7 }] });
    save.flush({
      mcpEnabled: false,
      activeBranchWindowDays: 30,
      analysisRetentionDays: 90,
      branchRetentionRules: [{ pattern: 'claude/*', days: 7 }],
    });
    await settle();

    expect(toastMessages()).toContain('Inactive branches are removed');
  });
});
