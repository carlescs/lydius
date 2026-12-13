import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { SIDEBAR_MENU, SidebarService } from '../../services/sidebar.service';
import { projectMenu, projectSettingsMenu } from './project-menus';

@Component({ template: '' })
class BlankPage {}

describe('project menus', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          {
            path: 'projects/:projectId/issues',
            component: BlankPage,
            data: { [SIDEBAR_MENU]: projectMenu },
          },
          {
            path: 'settings/projects/:projectId/rules',
            component: BlankPage,
            data: { [SIDEBAR_MENU]: projectSettingsMenu },
          },
        ]),
      ],
    });
  });

  async function menuAt(url: string) {
    await TestBed.inject(Router).navigateByUrl(url);
    return TestBed.inject(SidebarService).menu()!;
  }

  it("lists a project's pages, keeping the branch on branch-scoped ones", async () => {
    const menu = await menuAt('/projects/p1/issues?branch=feature%2Fx');

    expect(menu.scope).toBe('/projects/p1');
    expect(menu.items.map((i) => [i.label, i.link, i.queryParams])).toEqual([
      ['Analyses', ['/projects', 'p1'], { branch: 'feature/x' }],
      ['Issues', ['/projects', 'p1', 'issues'], { branch: 'feature/x' }],
      ['Merge requests', ['/projects', 'p1', 'merge-requests'], null],
      ['Dependencies', ['/projects', 'p1', 'dependencies'], { branch: 'feature/x' }],
      ['Architecture', ['/projects', 'p1', 'architecture'], { branch: 'feature/x' }],
    ]);
  });

  it("lists a project's settings sections", async () => {
    const menu = await menuAt('/settings/projects/p1/rules');

    expect(menu.scope).toBe('/settings/projects/p1');
    expect(menu.items.map((i) => [i.label, i.link])).toEqual([
      ['General', ['/settings/projects', 'p1']],
      ['Rules', ['/settings/projects', 'p1', 'rules']],
      ['Quality gate', ['/settings/projects', 'p1', 'quality-gate']],
      ['Exclusions', ['/settings/projects', 'p1', 'exclusions']],
    ]);
  });
});
