import { BreakpointObserver, BreakpointState } from '@angular/cdk/layout';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';
import { currentUser } from '../../testing/fixtures';
import { loadSession } from '../../testing/session';
import { SidebarComponent } from './sidebar.component';

@Component({ template: '' })
class BlankPage {}

describe('SidebarComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<SidebarComponent>;
  let element: HTMLElement;

  async function render(desktop: boolean, admin = true): Promise<void> {
    TestBed.configureTestingModule({
      imports: [SidebarComponent],
      providers: [
        provideRouter([{ path: '**', component: BlankPage }]),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: BreakpointObserver,
          useValue: {
            observe: () => of<BreakpointState>({ matches: desktop, breakpoints: {} }),
          },
        },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    await loadSession(http, currentUser({ isAdmin: admin }));
    fixture = TestBed.createComponent(SidebarComponent);
    element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  }

  const aside = () => element.querySelector('aside')!;
  const menuButton = () =>
    element.querySelector<HTMLButtonElement>('[aria-label="Open navigation"]')!;
  const button = (text: string) =>
    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(text))!;
  const linkTexts = () =>
    [...element.querySelectorAll('nav[aria-label="Main"] a')].map((a) => a.textContent?.trim());

  beforeEach(() => localStorage.clear());
  afterEach(() => http.verify());

  it('lists the pages for the user', async () => {
    await render(true, false);
    expect(linkTexts()).toEqual(['Overview', 'Projects']);
    expect(element.textContent).toContain('Ada');
    expect(button('Sign out')).toBeTruthy();
  });

  it('shows admins the settings', async () => {
    await render(true);
    expect(linkTexts()).toEqual(['Overview', 'Projects', 'Settings']);
    expect(element.querySelector('a[href="/settings"]')).toBeTruthy();
  });

  it('ends on the sign-in page after signing out', async () => {
    await render(true);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    button('Sign out').click();
    http.expectOne('/api/auth/sign-out').flush(null);
    await new Promise((resolve) => setTimeout(resolve));

    expect(navigate).toHaveBeenCalledWith('/sign-in');
  });

  describe('on mobile', () => {
    beforeEach(() => render(false));

    it('keeps the closed drawer out of reach', () => {
      expect(aside().hasAttribute('inert')).toBe(true);
      expect(aside().hasAttribute('data-open')).toBe(false);
      expect(menuButton().getAttribute('aria-expanded')).toBe('false');
    });

    it('opens the drawer from the menu button and closes it with Escape', async () => {
      menuButton().click();
      await fixture.whenStable();

      expect(aside().hasAttribute('data-open')).toBe(true);
      expect(aside().hasAttribute('inert')).toBe(false);
      expect(aside().getAttribute('role')).toBe('dialog');
      expect(menuButton().getAttribute('aria-expanded')).toBe('true');

      document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
      await fixture.whenStable();
      expect(aside().hasAttribute('data-open')).toBe(false);
    });

    it('closes the drawer from the backdrop and after navigating', async () => {
      menuButton().click();
      await fixture.whenStable();
      element.querySelector<HTMLElement>('[aria-hidden="true"].fixed')!.click();
      await fixture.whenStable();
      expect(aside().hasAttribute('data-open')).toBe(false);

      menuButton().click();
      await fixture.whenStable();
      await TestBed.inject(Router).navigateByUrl('/projects');
      await fixture.whenStable();
      expect(aside().hasAttribute('data-open')).toBe(false);
    });
  });

  describe('on desktop', () => {
    beforeEach(() => render(true));

    it('collapses to icons and remembers it', async () => {
      expect(aside().hasAttribute('inert')).toBe(false);
      button('Collapse sidebar').click();
      await fixture.whenStable();

      expect(aside().hasAttribute('data-compact')).toBe(true);
      const projects = element.querySelector<HTMLAnchorElement>('a[href="/projects"]')!;
      expect(projects.getAttribute('title')).toBe('Projects');
      expect(projects.querySelector('span')!.classList).toContain('sr-only');
      expect(localStorage.getItem('lydius.sidebar.collapsed')).toBe('true');

      button('Expand sidebar').click();
      await fixture.whenStable();
      expect(aside().hasAttribute('data-compact')).toBe(false);
      expect(localStorage.getItem('lydius.sidebar.collapsed')).toBe('false');
    });
  });
});
