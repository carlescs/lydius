import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { Params, RouterLink } from '@angular/router';
import { IconComponent } from '../../../../components/icon/icon.component';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { COLLAPSE_FROM_GROUPS, groupFindings } from '../../models/finding-groups';
import { FindingGroupBy, FindingItem, FindingSort } from '../../models/finding.model';
import { DismissalReasonPipe } from '../../pipes/dismissal-reason.pipe';
import { FindingKindPipe } from '../../pipes/finding-kind.pipe';

/**
 * Findings of one analysis, as given (already filtered, sorted and paged by the server). Each message
 * links to the finding's page, which shows the affected code, or for fixed findings to the fix. Dismissed findings are marked and muted.
 *
 * With `groupBy` the page's findings are arranged into one level of groups (ADR 0058); each header shows the
 * count, the worst severity and the new findings, and is a button that folds the group. Groups start collapsed
 * from six groups on. Filters narrow the list, grouping only arranges it.
 */
@Component({
  selector: 'app-findings-table',
  imports: [
    NgTemplateOutlet,
    RouterLink,
    IconComponent,
    SeverityBadgeComponent,
    DismissalReasonPipe,
    FindingKindPipe,
  ],
  templateUrl: './findings-table.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FindingsTableComponent {
  /** The listed analysis; a finding of another analysis (`FindingItem.analysisId`) links to its own. */
  readonly projectId = input.required<string>();
  readonly analysisId = input.required<string>();
  readonly findings = input.required<readonly FindingItem[]>();
  /**
   * For the baseline's findings an analysis fixed: that analysis. Each message then links to the
   * fix (the code before and after) instead of the finding's page.
   */
  readonly fixedIn = input<string | null>(null);
  /** One level of groups; flat when `none` (the default). The page resolves `auto` before passing it. */
  readonly groupBy = input<FindingGroupBy>('none');
  /** Set to make the Severity, Finding and Location headers sort buttons. */
  readonly sortable = input(false);
  readonly sort = input<FindingSort | ''>('');
  readonly sortChange = output<FindingSort | undefined>();

  protected readonly groups = computed(() =>
    this.groupBy() === 'none' ? [] : groupFindings(this.findings(), this.groupBy()),
  );

  private readonly mode = signal<'all' | 'none' | null>(null);
  private readonly overrides = signal<Readonly<Record<string, boolean>>>({});

  protected isOpen(key: string): boolean {
    const own = this.overrides()[key];
    if (own !== undefined) return own;
    const mode = this.mode();
    return mode ? mode === 'all' : this.groups().length < COLLAPSE_FROM_GROUPS;
  }

  protected toggle(key: string): void {
    this.overrides.update((o) => ({ ...o, [key]: !this.isOpen(key) }));
  }

  protected setAll(open: boolean): void {
    this.mode.set(open ? 'all' : 'none');
    this.overrides.set({});
  }

  protected ariaSort(column: 'severity' | 'rule' | 'location'): 'ascending' | 'none' {
    const sort = this.sort();
    const active = column === 'severity' ? sort === '' : sort === column;
    return active ? 'ascending' : 'none';
  }

  /**
   * The list's filter, passed on to each finding's page so it links back to this list and to the previous
   * and next finding in it.
   */
  readonly listParams = input<Params | null>(null);
}
