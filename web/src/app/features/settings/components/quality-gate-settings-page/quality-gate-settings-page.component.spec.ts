import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DEFAULT_QUALITY_GATE_POLICY } from '../../../../models/quality-gate.model';
import { QualityGateSettingsPageComponent } from './quality-gate-settings-page.component';
import { toastMessages } from '../../../../testing/toasts';

describe('QualityGateSettingsPageComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<QualityGateSettingsPageComponent>;
  let element: HTMLElement;

  async function render(qualityGate = DEFAULT_QUALITY_GATE_POLICY): Promise<void> {
    fixture = TestBed.createComponent(QualityGateSettingsPageComponent);
    element = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/admin/settings').flush({
      mcpEnabled: false,
      passkeysEnabled: true,
      activeBranchWindowDays: 30,
      analysisRetentionDays: 90,
      qualityGate,
    });
    await fixture.whenStable();
  }

  async function settle(): Promise<void> {
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    await fixture.whenStable();
  }

  function button(text: string): HTMLButtonElement {
    return [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(text))!;
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [QualityGateSettingsPageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('loads and saves global quality gate conditions', async () => {
    await render();
    expect(button('Save quality gate').disabled).toBe(true);

    button('Add condition').click();
    await fixture.whenStable();
    expect(button('Save quality gate').disabled).toBe(false);

    button('Save quality gate').click();
    await settle();

    const patch = http.expectOne({ method: 'PATCH', url: '/api/admin/settings' });
    expect(patch.request.body).toEqual({
      qualityGate: {
        conditions: [
          { scope: 'New', severity: 'High', match: 'AtOrAbove', maxIssues: 0 },
          {
            scope: 'New',
            severity: 'Critical',
            match: 'AtOrAbove',
            maxIssues: 0,
            category: 'Code',
          },
        ],
        coverage: null,
      },
    });
    patch.flush({
      mcpEnabled: false,
      passkeysEnabled: true,
      activeBranchWindowDays: 30,
      analysisRetentionDays: 90,
      qualityGate: patch.request.body.qualityGate,
    });
    await settle();

    expect(toastMessages()).toContain('Quality gate saved');
    expect(button('Save quality gate').disabled).toBe(true);
  });

  it('restores default conditions and discards unsaved edits', async () => {
    await render({
      conditions: [{ scope: 'Open', severity: 'Medium', match: 'AtOrAbove', maxIssues: 5 }],
    });

    button('Add condition').click();
    await fixture.whenStable();
    expect(element.querySelectorAll('li[data-condition-index]')).toHaveLength(2);

    button('Discard changes').click();
    await fixture.whenStable();
    expect(element.querySelectorAll('li[data-condition-index]')).toHaveLength(1);
    expect(button('Save quality gate').disabled).toBe(true);

    button('Restore default').click();
    await fixture.whenStable();
    expect(button('Save quality gate').disabled).toBe(false);
    button('Save quality gate').click();
    await settle();

    const patch = http.expectOne({ method: 'PATCH', url: '/api/admin/settings' });
    expect(patch.request.body).toEqual({ qualityGate: DEFAULT_QUALITY_GATE_POLICY });
    patch.flush({
      mcpEnabled: false,
      passkeysEnabled: true,
      activeBranchWindowDays: 30,
      analysisRetentionDays: 90,
      qualityGate: DEFAULT_QUALITY_GATE_POLICY,
    });
    await settle();
  });
});
