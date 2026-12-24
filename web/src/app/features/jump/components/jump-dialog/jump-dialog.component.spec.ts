import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { JumpMode, JumpService } from '../../../../services/jump.service';
import { SIDEBAR_MENU, SidebarService } from '../../../../services/sidebar.service';
import { hasOpenDialog, openDialog } from '../../../../testing/dialogs';
import { currentUser } from '../../../../testing/fixtures';
import { loadSession } from '../../../../testing/session';
import { projectMenu } from '../../../projects/project-menus';

@Component({ template: '' })
class BlankPage {}

describe('JumpDialogComponent', () => {
  let http: HttpTestingController;
  let router: Router;
  let dialog: HTMLElement;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([
          {
            path: 'projects/:projectId/issues',
            component: BlankPage,
            data: { [SIDEBAR_MENU]: projectMenu },
          },
          { path: '**', component: BlankPage },
        ]),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
  });

  async function open(url: string, mode?: JumpMode, isAdmin = false): Promise<void> {
    await loadSession(http, currentUser({ isAdmin }));
    TestBed.inject(SidebarService);
    await router.navigateByUrl(url);
    TestBed.inject(SidebarService).setTitle('/projects/p1', 'alpha');
    await TestBed.inject(JumpService).open(mode);
    dialog = await openDialog();
    http.expectOne('/api/projects').flush([
      { id: 'p1', name: 'alpha' },
      { id: 'p2', name: 'shop-api' },
      { id: 'p3', name: 'workshop' },
    ]);
    await openDialog();
  }

  const options = () =>
    [...dialog.querySelectorAll('[role="option"] > span:first-of-type')].map((o) =>
      o.textContent?.trim(),
    );
  const selected = () => dialog.querySelector('[aria-selected="true"] > span')?.textContent?.trim();
  const field = () => dialog.querySelector('input')!;
  function type(text: string): void {
    field().value = text;
    field().dispatchEvent(new Event('input'));
    TestBed.tick();
  }
  function press(key: string): void {
    field().dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true }));
    TestBed.tick();
  }

  it('lists the pages of the project, other projects and the main pages', async () => {
    await open('/projects/p1/issues');

    expect(
      [...dialog.querySelectorAll('[role="group"]')].map(
        (g) => g.ariaLabel ?? g.getAttribute('aria-label'),
      ),
    ).toEqual(['alpha', 'Projects', 'Pages']);
    expect(options().slice(0, 3)).toEqual(['Overview', 'Analyses', 'Issues']);
    expect(options()).not.toContain('Users');
  });

  it('opens the first match with Enter, or another with the arrows', async () => {
    await open('/');
    type('shop');
    expect(options().slice(0, 2)).toEqual(['shop-api', 'workshop']);
    expect(selected()).toBe('shop-api');
    press('ArrowDown');
    expect(selected()).toBe('workshop');
    expect(field().getAttribute('aria-activedescendant')).toBe(
      dialog.querySelector('[aria-selected="true"]')?.id,
    );
    press('ArrowUp');
    press('Enter');

    expect(await hasOpenDialog()).toBe(false);
    await vi.waitFor(() => expect(router.url).toBe('/projects/p2'));
  });

  it("searches the project's issues and the advisories for the text", async () => {
    await open('/projects/p1/issues');
    type('log4j');

    expect(options()).toEqual(['Code issues of alpha with “log4j”', 'All advisories with “log4j”']);
    press('Enter');
    await vi.waitFor(() => expect(router.url).toBe('/projects/p1/issues?q=log4j'));
  });

  it('finds the settings for admins', async () => {
    await open('/', 'jump', true);
    type('users');
    expect(options()[0]).toBe('Users');
  });

  it('switches project, keeping the page but not the branch', async () => {
    await open('/projects/p1/issues?branch=dev', 'project');

    expect(options()).toEqual(['alpha', 'shop-api', 'workshop']);
    expect(dialog.querySelector('[role="option"]')?.textContent).toContain('Current');
    type('nothing');
    expect(dialog.textContent).toContain('No project has that name.');
    type('work');
    press('Enter');
    await vi.waitFor(() => expect(router.url).toBe('/projects/p3/issues'));
  });
});
