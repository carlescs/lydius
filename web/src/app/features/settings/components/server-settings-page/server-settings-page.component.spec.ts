import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ServerSettingsPageComponent } from './server-settings-page.component';

describe('ServerSettingsPageComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<ServerSettingsPageComponent>;
  let element: HTMLElement;

  async function render(mcpEnabled: boolean): Promise<HTMLInputElement> {
    fixture = TestBed.createComponent(ServerSettingsPageComponent);
    element = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/admin/settings').flush({ mcpEnabled });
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
    save.flush({ mcpEnabled: true });
    await settle();

    expect(checkbox.checked).toBe(true);
    expect(element.querySelector('[role="status"]')?.textContent).toContain('MCP is on');
  });

  it('turns MCP off and says what happens to the tokens', async () => {
    const checkbox = await render(true);

    checkbox.click();
    await settle();
    http.expectOne({ method: 'PATCH', url: '/api/admin/settings' }).flush({ mcpEnabled: false });
    await settle();

    expect(element.querySelector('[role="status"]')?.textContent).toContain('stop working');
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
});
