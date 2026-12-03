import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AppComponent } from './app.component';
import { currentUser } from './testing/fixtures';
import { loadSession } from './testing/session';

describe('AppComponent', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [AppComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(): Promise<HTMLElement> {
    const fixture = TestBed.createComponent(AppComponent);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('shows nothing until the session is known', async () => {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('app-brand')).toBeNull();
    expect(element.querySelector('app-sidebar')).toBeNull();
    expect(element.querySelector('router-outlet')).toBeNull();
  });

  it('gives signed-in users the sidebar and a router outlet', async () => {
    await loadSession(http, currentUser());
    const element = await render();

    expect(element.querySelector('app-sidebar')).toBeTruthy();
    expect(element.querySelector('router-outlet')).toBeTruthy();
  });

  it('shows signed-out visitors only the brand', async () => {
    await loadSession(http, null);
    const element = await render();

    expect(element.querySelector('app-sidebar')).toBeNull();
    expect(element.querySelector('app-brand')).toBeTruthy();
    expect(element.querySelector('router-outlet')).toBeTruthy();
  });
});
