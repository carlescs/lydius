import { BreakpointObserver, BreakpointState } from '@angular/cdk/layout';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';
import { SidebarMenu, SidebarService } from '../../services/sidebar.service';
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
  const button = (text: string) =>
    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(text))!;
  const linkTexts = () =>
    [...element.querySelectorAll('nav[aria-label="Main"] a')].map((a) => a.textContent?.trim());

  beforeEach(() => localStorage.clear());
  afterEach(() => http.verify());

  it('lists the main pages for non-admin users without settings', async () => {
    await render(true, false);
    expect(linkTexts()).toEqual(['Overview', 'Projects']);
    expect(element.querySelector('a[href="/settings"]')).toBeNull();
  });

  it('shows admins the main settings at the bottom of the sidebar', async () => {
    await render(true);
    expect(linkTexts()).toEqual(['Overview', 'Projects']);
    const settingsLink = element.querySelector<HTMLAnchorElement>('a[href="/settings"]')!;
    expect(settingsLink).toBeTruthy();
    expect(settingsLink.closest('nav[aria-label="Main"]')).toBeNull();
    expect(settingsLink.closest('div.border-t')).toBeTruthy();
  });

  describe("with a page's own menu", () => {
    const exact = {
      paths: 'exact',
      queryParams: 'ignored',
      matrixParams: 'ignored',
      fragment: 'ignored',
    } as const;
    const projectMenu: SidebarMenu = {
      scope: '/projects/p1',
      title: 'alpha',
      icon: 'folder',
      items: [
        {
          label: 'Analyses',
          icon: 'clock',
          link: ['/projects', 'p1'],
          queryParams: { branch: 'dev' },
          activeOptions: exact,
        },
        {
          label: 'Issues',
          icon: 'warning',
          link: ['/projects', 'p1', 'issues'],
          activeOptions: exact,
        },
      ],
    };
    const mainNav = () => element.querySelector('nav[aria-label="Main"]')!;
    const pageNav = () => element.querySelector('nav[aria-label="alpha"]');

    async function openProject(): Promise<SidebarService> {
      await render(true);
      await TestBed.inject(Router).navigateByUrl('/projects/p1/issues');
      const sidebar = TestBed.inject(SidebarService);
      sidebar.setMenu(projectMenu);
      await fixture.whenStable();
      return sidebar;
    }

    it('shows it in place of the main menu', async () => {
      await openProject();

      expect(mainNav().hasAttribute('inert')).toBe(true);
      expect(pageNav()!.hasAttribute('inert')).toBe(false);
      const links = [...pageNav()!.querySelectorAll('a')];
      expect(links.map((a) => [a.textContent?.trim(), a.getAttribute('href')])).toEqual([
        ['Analyses', '/projects/p1?branch=dev'],
        ['Issues', '/projects/p1/issues'],
      ]);
      expect(links[1].getAttribute('aria-current')).toBe('page');
    });

    it('goes back to the main menu and returns to the page menu', async () => {
      await openProject();

      button('Main menu').click();
      await fixture.whenStable();
      expect(mainNav().hasAttribute('inert')).toBe(false);
      expect(pageNav()!.hasAttribute('inert')).toBe(true);

      button('alpha').click();
      await fixture.whenStable();
      expect(mainNav().hasAttribute('inert')).toBe(true);
      expect(pageNav()!.hasAttribute('inert')).toBe(false);
    });

    it('keeps the chosen menu within the scope and drops the page menu outside it', async () => {
      const sidebar = await openProject();
      button('Main menu').click();
      await fixture.whenStable();

      const router = TestBed.inject(Router);
      await router.navigateByUrl('/projects/p1/dependencies?branch=dev');
      sidebar.setMenu(projectMenu);
      await fixture.whenStable();
      expect(mainNav().hasAttribute('inert')).toBe(false);

      await router.navigateByUrl('/projects/p10');
      await fixture.whenStable();
      expect(sidebar.menu()).toBeNull();
      expect(pageNav()).toBeNull();
      expect(mainNav().hasAttribute('inert')).toBe(false);
      expect(button('alpha')).toBeUndefined();
    });

    it('brings the page menu back from the Settings link', async () => {
      const sidebar = await openProject();
      button('Main menu').click();
      await fixture.whenStable();
      element.querySelector<HTMLAnchorElement>('a[href="/settings"]')!.click();
      expect(sidebar.shownLevel()).toBe(0);
    });

    it('nests a menu within the scope of another, with ways back and forth', async () => {
      await render(true);
      await TestBed.inject(Router).navigateByUrl('/settings/projects/p1/rules');
      const sidebar = TestBed.inject(SidebarService);
      sidebar.setMenu({ ...projectMenu, scope: '/settings', title: 'Settings' });
      sidebar.setMenu({ ...projectMenu, scope: '/settings/projects/p1' });
      await fixture.whenStable();

      const settingsNav = () => element.querySelector('nav[aria-label="Settings"]')!;
      expect(mainNav().hasAttribute('inert')).toBe(true);
      expect(settingsNav().hasAttribute('inert')).toBe(true);
      expect(pageNav()!.hasAttribute('inert')).toBe(false);

      // Back from the project's settings goes to the settings, not the main menu.
      pageNav()!.querySelector('button')!.click();
      await fixture.whenStable();
      expect(pageNav()!.querySelector('button')!.textContent).toContain('Settings');
      expect(settingsNav().hasAttribute('inert')).toBe(false);

      // The settings menu leads forward to the project's settings again.
      [...settingsNav().querySelectorAll('button')]
        .find((b) => b.textContent?.includes('alpha'))!
        .click();
      await fixture.whenStable();
      expect(pageNav()!.hasAttribute('inert')).toBe(false);

      // Leaving the project's settings for another section keeps the settings menu, now shown.
      await TestBed.inject(Router).navigateByUrl('/settings/users');
      await fixture.whenStable();
      expect(pageNav()).toBeNull();
      expect(settingsNav().hasAttribute('inert')).toBe(false);
    });

    it('shows the menu of another scope right away', async () => {
      const sidebar = await openProject();
      button('Main menu').click();
      sidebar.setMenu({ ...projectMenu, scope: '/projects/p2', title: 'beta' });
      await fixture.whenStable();
      expect(element.querySelector('nav[aria-label="beta"]')!.hasAttribute('inert')).toBe(false);
    });
  });

  describe('on mobile', () => {
    beforeEach(() => render(false));

    it('keeps the closed drawer out of reach', () => {
      expect(aside().hasAttribute('inert')).toBe(true);
      expect(aside().hasAttribute('data-open')).toBe(false);
    });

    it('opens the drawer and closes it with Escape', async () => {
      const sidebar = TestBed.inject(SidebarService);
      sidebar.toggleOpen();
      await fixture.whenStable();

      expect(aside().hasAttribute('data-open')).toBe(true);
      expect(aside().hasAttribute('inert')).toBe(false);
      expect(aside().getAttribute('role')).toBe('dialog');

      document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
      await fixture.whenStable();
      expect(aside().hasAttribute('data-open')).toBe(false);
    });

    it('closes the drawer from the backdrop and after navigating', async () => {
      const sidebar = TestBed.inject(SidebarService);
      sidebar.toggleOpen();
      await fixture.whenStable();
      element.querySelector<HTMLElement>('[aria-hidden="true"].fixed')!.click();
      await fixture.whenStable();
      expect(aside().hasAttribute('data-open')).toBe(false);

      sidebar.toggleOpen();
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
      expect(projects.querySelector('span')!.classList).toContain('opacity-0');
      expect(localStorage.getItem('lydius.sidebar.collapsed')).toBe('true');

      button('Expand sidebar').click();
      await fixture.whenStable();
      expect(aside().hasAttribute('data-compact')).toBe(false);
      expect(localStorage.getItem('lydius.sidebar.collapsed')).toBe('false');
    });
  });
});
