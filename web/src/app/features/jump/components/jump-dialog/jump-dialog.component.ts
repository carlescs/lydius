import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import {
  afterRenderEffect,
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  inject,
  linkedSignal,
  signal,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { IconComponent } from '../../../../components/icon/icon.component';
import { AuthService } from '../../../../services/auth.service';
import { JumpDialogData } from '../../../../services/jump.service';
import { SidebarService } from '../../../../services/sidebar.service';
import { ProjectsService } from '../../../projects/services/projects.service';
import { JumpEntry, JumpGroup, jumpGroup } from '../../models/jump-entries';

/** Projects listed next to the other groups; typing narrows them. */
const PROJECTS_SHOWN = 8;

const PAGES: readonly JumpEntry[] = [
  { label: 'Overview', icon: 'home', link: ['/'] },
  { label: 'Projects', icon: 'folder', link: ['/projects'] },
  { label: 'Advisories', icon: 'shield', link: ['/advisories'] },
  { label: 'Account', icon: 'user', link: ['/account'] },
];

const settings = (label: string, path: string, icon: JumpEntry['icon']): JumpEntry => ({
  label,
  icon,
  link: ['/settings', path],
  hint: 'Settings',
});

const ADMIN_PAGES: readonly JumpEntry[] = [
  settings('Manage projects', 'projects', 'folder'),
  settings('Users', 'users', 'users'),
  settings('Sign-in', 'sign-in', 'key'),
  settings('Rules', 'rules', 'shield'),
  settings('Quality gate', 'quality-gate', 'check-circle'),
  settings('Server', 'server', 'settings'),
  settings('Tasks', 'tasks', 'clock'),
];

/**
 * Goes anywhere by name (ADR 0084): the pages of the project the user is in, other projects, the
 * dashboard's pages, and a search for the text in the project's issues or in the advisories. As the
 * project switcher it lists the projects only, and opens the same page of the one chosen.
 *
 * A combobox: focus stays in the field while the arrow keys move through the list.
 */
@Component({
  selector: 'app-jump-dialog',
  imports: [RouterLink, IconComponent],
  templateUrl: './jump-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'dialog-panel !gap-0 !overflow-hidden !p-0' },
})
export class JumpDialogComponent {
  private readonly ref = inject(DialogRef);
  private readonly router = inject(Router);
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly isAdmin = inject(AuthService).isAdmin;
  protected readonly switching = inject<JumpDialogData>(DIALOG_DATA).mode === 'project';

  protected readonly projects = inject(ProjectsService).projects();
  /** The menu of the project the user is in, if any. */
  private readonly menu = inject(SidebarService).projectMenu;

  protected readonly query = signal('');

  private readonly projectEntries = computed<readonly JumpEntry[]>(() => {
    const menu = this.menu();
    const all = this.projects.hasValue() ? this.projects.value() : [];
    return all.map((p) => ({
      label: p.name,
      icon: 'folder',
      link: this.switching && menu ? menu.project.linkFor(p.id) : ['/projects', p.id],
      hint: p.id === menu?.project.id ? 'Current' : undefined,
    }));
  });

  protected readonly groups = computed<readonly JumpGroup[]>(() => {
    const query = this.query().trim();
    if (this.switching) return shown([jumpGroup('Projects', this.projectEntries(), query)]);
    const menu = this.menu();
    const here = menu ? jumpGroup(menu.title, menu.items, query) : null;
    const pages = jumpGroup(
      'Pages',
      this.isAdmin() ? [...PAGES, ...ADMIN_PAGES] : PAGES,
      query,
      // Before typing, the settings would only push the projects out of sight.
      query ? Infinity : PAGES.length,
    );
    const projects = jumpGroup('Projects', this.projectEntries(), query, PROJECTS_SHOWN);
    return shown([here, projects, { ...pages, more: 0 }, query ? this.searches(query) : null]);
  });

  /** Lists that can be searched for the text itself. */
  private searches(query: string): JumpGroup {
    const menu = this.menu();
    const issues: JumpEntry[] = menu
      ? [
          {
            label: `Code issues of ${menu.title} with “${query}”`,
            icon: 'search',
            link: ['/projects', menu.project.id, 'issues'],
            queryParams: { q: query },
          },
        ]
      : [];
    return {
      label: 'Search',
      entries: [
        ...issues,
        {
          label: `All advisories with “${query}”`,
          icon: 'search',
          link: ['/advisories'],
          queryParams: { scope: 'all', q: query },
        },
      ],
      more: 0,
    };
  }

  protected readonly entries = computed(() => this.groups().flatMap((g) => g.entries));
  /** The entry Enter opens; the first one again whenever the text changes. */
  protected readonly active = linkedSignal({ source: this.query, computation: () => 0 });
  protected readonly activeEntry = computed(
    () => this.entries()[Math.min(this.active(), this.entries().length - 1)],
  );

  private readonly keepInView = afterRenderEffect(() => {
    const index = this.entries().indexOf(this.activeEntry());
    this.element.querySelector(`#jump-${index}`)?.scrollIntoView?.({ block: 'nearest' });
  });

  protected onKeydown(event: KeyboardEvent): void {
    const count = this.entries().length;
    const current = this.entries().indexOf(this.activeEntry());
    const targets: Record<string, number> = {
      ArrowDown: (current + 1) % count,
      ArrowUp: (current - 1 + count) % count,
    };
    if (event.key === 'Enter' && this.activeEntry() && !event.isComposing) {
      event.preventDefault();
      this.go(this.activeEntry());
    } else if (event.key in targets && count > 0) {
      event.preventDefault();
      this.active.set(targets[event.key]);
    }
  }

  protected go(entry: JumpEntry): void {
    this.ref.close();
    void this.router.navigate([...entry.link], { queryParams: entry.queryParams });
  }

  /** A plain click closes the dialog; the link navigates. With a modifier it opens a tab and stays. */
  protected onClick(event: MouseEvent): void {
    if (!event.ctrlKey && !event.metaKey && !event.shiftKey) this.ref.close();
  }
}

const shown = (groups: readonly (JumpGroup | null)[]): JumpGroup[] =>
  groups.filter((g): g is JumpGroup => !!g && g.entries.length > 0);
