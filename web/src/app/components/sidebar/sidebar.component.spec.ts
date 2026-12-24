import { BreakpointObserver, BreakpointState } from '@angular/cdk/layout';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router, Routes } from '@angular/router';
import { of } from 'rxjs';
import { SIDEBAR_MENU, SidebarMenuFactory, SidebarService } from '../../services/sidebar.service';
import { JumpService } from '../../services/jump.service';
import { currentUser } from '../../testing/fixtures';
import { loadSession } from '../../testing/session';
import { SidebarComponent } from './sidebar.component';

@Component({ template: '' })
class BlankPage {}

describe('SidebarComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<SidebarComponent>;
  let element: HTMLElement;

  async function render(
    desktop: boolean,
    admin = true,
    routes: Routes = [{ path: '**', component: BlankPage }],
  ): Promise<void> {
    TestBed.configureTestingModule({
      imports: [SidebarComponent],
      providers: [
        provideRouter(routes),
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
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/info').flush({ name: 'Lydius', version: '1.2.3' });
    await fixture.whenStable();
  }

  const aside = () => element.querySelector('aside')!;
  const button = (text: string) =>
    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(text))!;
  const linkTexts = () =>
    [...element.querySelectorAll('nav[aria-label="Main"] a')].map((a) => a.textContent?.trim());

  beforeEach(() => localStorage.clear());
  afterEach(() => http.verify());

  it('shows the server version in the footer, hidden from the collapsed sidebar', async () => {
    await render(true);
    const version = () => element.querySelector('footer > span')!;
    expect(version().textContent?.trim()).toBe('Lydius 1.2.3');
    expect(version().getAttribute('aria-hidden')).toBeNull();

    button('Collapse sidebar').click();
    await fixture.whenStable();

    expect(version().getAttribute('aria-hidden')).toBe('true');
  });

  it('lists the main pages for non-admin users without settings', async () => {
    await render(true, false);
    expect(linkTexts()).toEqual(['Overview', 'Projects', 'Advisories']);
    expect(element.querySelector('a[href="/settings"]')).toBeNull();
  });

  it('shows admins the main settings at the bottom of the sidebar', async () => {
    await render(true);
    expect(linkTexts()).toEqual(['Overview', 'Projects', 'Advisories']);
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
    const projectMenu: SidebarMenuFactory = (route) => {
      const id = route.paramMap.get('id')!;
      return {
        scope: `/projects/${id}`,
        title: 'Project',
        awaitsTitle: true,
        icon: 'folder',
        items: [
          {
            label: 'Analyses',
            icon: 'clock',
            link: ['/projects', id],
            queryParams: { branch: route.queryParamMap.get('branch') },
            activeOptions: exact,
          },
          {
            label: 'Issues',
            icon: 'warning',
            link: ['/projects', id, 'issues'],
            activeOptions: exact,
          },
        ],
      };
    };
    const nestedMenu: SidebarMenuFactory = (route) => ({
      scope: `/settings/projects/${route.paramMap.get('id')}`,
      title: 'Project',
      icon: 'folder',
      items: [],
    });
    const settingsMenu: SidebarMenuFactory = () => ({
      scope: '/settings',
      title: 'Settings',
      icon: 'settings',
      items: [],
    });
    const routes: Routes = [
      { path: 'projects/:id', component: BlankPage, data: { [SIDEBAR_MENU]: projectMenu } },
      { path: 'projects/:id/:page', component: BlankPage, data: { [SIDEBAR_MENU]: projectMenu } },
      {
        path: 'settings',
        data: { [SIDEBAR_MENU]: settingsMenu },
        children: [
          { path: 'users', component: BlankPage },
          { path: 'projects/:id', component: BlankPage, data: { [SIDEBAR_MENU]: nestedMenu } },
        ],
      },
      { path: '**', component: BlankPage },
    ];
    const mainNav = () => element.querySelector('nav[aria-label="Main"]')!;
    const nav = (label: string) => element.querySelector(`nav[aria-label="${label}"]`);
    const shown = () =>
      [...element.querySelectorAll('aside nav')]
        .filter((n) => !n.hasAttribute('inert'))
        .map((n) => n.getAttribute('aria-label'));

    async function open(url: string): Promise<SidebarService> {
      await render(true, true, routes);
      await TestBed.inject(Router).navigateByUrl(url);
      await fixture.whenStable();
      return TestBed.inject(SidebarService);
    }

    it('shows the menu the route declares in place of the main menu', async () => {
      await open('/projects/p1/issues?branch=dev');

      expect(shown()).toEqual(['Project']);
      expect(mainNav().hasAttribute('inert')).toBe(true);
      const links = [...nav('Project')!.querySelectorAll('a')];
      expect(links.map((a) => [a.textContent?.trim(), a.getAttribute('href')])).toEqual([
        ['Analyses', '/projects/p1?branch=dev'],
        ['Issues', '/projects/p1/issues'],
      ]);
      expect(links[1].getAttribute('aria-current')).toBe('page');
    });

    it('shows the menu without sliding when a page is opened directly', async () => {
      await render(true, true, routes);
      // The sidebar is there before the first navigation ends, as when the app starts.
      const router = TestBed.inject(Router);
      await router.navigateByUrl('/projects/p1');
      fixture.detectChanges();
      expect(nav('Project')!.classList).toContain('transition-none');
      expect(mainNav().classList).toContain('transition-none');
    });

    it('takes the title a page gives its menu, with a placeholder until then', async () => {
      const sidebar = await open('/projects/p1');
      const heading = () => nav(sidebar.menus()[0].title)!.querySelector('p')!;
      expect(heading().querySelector('.animate-pulse, [class*="animate-pulse"]')).toBeTruthy();

      sidebar.setTitle('/projects/p1', 'alpha');
      await fixture.whenStable();
      expect(nav('alpha')).toBeTruthy();
      expect(heading().textContent?.trim()).toBe('alpha');
    });

    it("switches project from the name of a project's menu", async () => {
      const link = (other: string) => ['/projects', other];
      const menu: SidebarMenuFactory = (route) => ({
        ...projectMenu(route),
        project: { id: 'p1', linkFor: link },
      });
      await render(true, true, [
        { path: 'projects/:id', component: BlankPage, data: { [SIDEBAR_MENU]: menu } },
      ]);
      const jump = vi.spyOn(TestBed.inject(JumpService), 'open').mockResolvedValue();
      await TestBed.inject(Router).navigateByUrl('/projects/p1');
      TestBed.inject(SidebarService).setTitle('/projects/p1', 'alpha');
      await fixture.whenStable();

      button('Switch project').click();
      expect(button('Switch project').textContent).toContain('alpha');
      expect(jump).toHaveBeenCalledWith('project');
    });

    it('goes back to the main menu and returns to the page menu', async () => {
      await open('/projects/p1/issues');

      button('Main menu').click();
      await fixture.whenStable();
      expect(shown()).toEqual(['Main']);

      button('Project').click();
      await fixture.whenStable();
      expect(shown()).toEqual(['Project']);
    });

    it('keeps the chosen menu within the scope and drops the page menu outside it', async () => {
      const sidebar = await open('/projects/p1/issues');
      button('Main menu').click();
      await fixture.whenStable();

      const router = TestBed.inject(Router);
      await router.navigateByUrl('/projects/p1/dependencies?branch=dev');
      await fixture.whenStable();
      expect(shown()).toEqual(['Main']);

      await router.navigateByUrl('/elsewhere');
      await fixture.whenStable();
      expect(sidebar.menu()).toBeNull();
      expect(nav('Project')).toBeNull();
      expect(shown()).toEqual(['Main']);
      expect(button('Project')).toBeUndefined();
    });

    it('shows the menu of another scope right away', async () => {
      await open('/projects/p1');
      button('Main menu').click();
      await TestBed.inject(Router).navigateByUrl('/projects/p2');
      await fixture.whenStable();
      expect(shown()).toEqual(['Project']);
    });

    it('brings the page menu back from the Settings link', async () => {
      const sidebar = await open('/projects/p1');
      button('Main menu').click();
      await fixture.whenStable();
      element.querySelector<HTMLAnchorElement>('a[href="/settings"]')!.click();
      expect(sidebar.shownLevel()).toBe(0);
    });

    it('nests a menu within the scope of another, with ways back and forth', async () => {
      await open('/settings/projects/p1');
      expect(shown()).toEqual(['Project']);
      expect(mainNav().hasAttribute('inert')).toBe(true);

      // Back from the project's settings goes to the settings, not the main menu.
      const back = nav('Project')!.querySelector('button')!;
      expect(back.textContent).toContain('Settings');
      back.click();
      await fixture.whenStable();
      expect(shown()).toEqual(['Settings']);

      // The settings menu leads forward to the project's settings again.
      [...nav('Settings')!.querySelectorAll('button')]
        .find((b) => b.textContent?.includes('Project'))!
        .click();
      await fixture.whenStable();
      expect(shown()).toEqual(['Project']);

      // Leaving the project's settings for another section keeps the settings menu, now shown.
      await TestBed.inject(Router).navigateByUrl('/settings/users');
      await fixture.whenStable();
      expect(nav('Project')).toBeNull();
      expect(shown()).toEqual(['Settings']);
    });
  });

  describe('on mobile', () => {
    beforeEach(() => render(false));

    it('keeps the closed drawer out of reach', () => {
      expect(aside().hasAttribute('inert')).toBe(true);
      expect('open' in aside().dataset).toBe(false);
    });

    it('opens the drawer and closes it with Escape', async () => {
      const sidebar = TestBed.inject(SidebarService);
      sidebar.toggleOpen();
      await fixture.whenStable();

      expect('open' in aside().dataset).toBe(true);
      expect(aside().hasAttribute('inert')).toBe(false);
      expect(aside().getAttribute('role')).toBe('dialog');

      document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
      await fixture.whenStable();
      expect('open' in aside().dataset).toBe(false);
    });

    it('closes the drawer from the backdrop and after navigating', async () => {
      const sidebar = TestBed.inject(SidebarService);
      sidebar.toggleOpen();
      await fixture.whenStable();
      element.querySelector<HTMLElement>('[aria-hidden="true"].fixed')!.click();
      await fixture.whenStable();
      expect('open' in aside().dataset).toBe(false);

      sidebar.toggleOpen();
      await fixture.whenStable();
      await TestBed.inject(Router).navigateByUrl('/projects');
      await fixture.whenStable();
      expect('open' in aside().dataset).toBe(false);
    });
  });

  describe('on desktop', () => {
    beforeEach(() => render(true));

    it('collapses to icons and remembers it', async () => {
      expect(aside().hasAttribute('inert')).toBe(false);
      button('Collapse sidebar').click();
      await fixture.whenStable();

      expect('compact' in aside().dataset).toBe(true);
      const projects = element.querySelector<HTMLAnchorElement>('a[href="/projects"]')!;
      expect(projects.getAttribute('title')).toBe('Projects');
      expect(projects.querySelector('span')!.classList).toContain('opacity-0');
      expect(localStorage.getItem('lydius.sidebar.collapsed')).toBe('true');

      button('Expand sidebar').click();
      await fixture.whenStable();
      expect('compact' in aside().dataset).toBe(false);
      expect(localStorage.getItem('lydius.sidebar.collapsed')).toBe('false');
    });
  });
});
