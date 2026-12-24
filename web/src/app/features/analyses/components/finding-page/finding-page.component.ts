import { Dialog } from '@angular/cdk/dialog';
import { LowerCasePipe } from '@angular/common';
import {
  afterRenderEffect,
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  input,
  numberAttribute,
  signal,
  viewChild,
} from '@angular/core';
import { Params, Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import {
  CodeAnnotation,
  CodeGutterBadge,
  CodeLineBadge,
  CodeViewerComponent,
} from '../../../../components/code-viewer/code-viewer.component';
import { IconComponent } from '../../../../components/icon/icon.component';
import { PageHeaderComponent } from '../../../../components/page-header/page-header.component';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { blockingSpansCategories, SEVERITIES, Severity } from '../../../../models/analysis.model';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { apiErrorMessage } from '../../../../services/api.service';
import { DialogService } from '../../../../services/dialog.service';
import { isShortcutKey } from '../../../../services/keyboard';
import { useShortcuts } from '../../../../services/shortcuts.service';
import { ToastService } from '../../../../services/toast.service';
import { RulesService } from '../../../rules/services/rules.service';
import {
  codeSmellOf,
  CodeSnippet,
  DismissedFilter,
  FindingCategory,
  FindingFilter,
  FindingItem,
  hotspotOf,
  IssueDismissal,
  kindsOf,
  listQueryParams,
  toFindingGroupBy,
  toBlocking,
  toFindingSort,
} from '../../models/finding.model';
import { DismissalReasonPipe } from '../../pipes/dismissal-reason.pipe';
import { FindingKindPipe } from '../../pipes/finding-kind.pipe';
import { PackageRefPipe } from '../../pipes/package-ref.pipe';
import { AnalysesService } from '../../services/analyses.service';
import { ComplexityBreakdownComponent } from '../complexity-breakdown/complexity-breakdown.component';
import {
  DismissDialogComponent,
  DismissDialogData,
} from '../dismiss-dialog/dismiss-dialog.component';
import { PageErrorComponent } from '../../../../components/page-error/page-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { pageTitle } from '../../../../services/page-title';
import { WhenPipe } from '../../../../pipes/when.pipe';
import { nameProjectMenu } from '../../../projects/project-menus';

const toSeverity = (value: unknown): Severity | undefined => SEVERITIES.find((s) => s === value);
const toDismissed = (value: unknown): DismissedFilter | undefined =>
  value === 'show' || value === 'only' ? value : undefined;

/** A finding next to this one in the list it was opened from, and the list page it is on. */
export interface FindingNeighbour {
  readonly id: number;
  readonly analysisId: string;
  readonly page: number;
}

/**
 * `/projects/:projectId/analyses/:analysisId/findings/:findingId?tab=advisories&severity=…&ruleId=…&newOnly=true&dismissed=show&page=2`:
 * one finding, with the lines of code it points at. The query string is the filter of the analysis's
 * list the finding was opened from: the page links back to that list and to the previous and next
 * finding in it. The rule's name and description come from `GET /api/rules`.
 * Code comes from the CLI (a few lines around the finding, or the full method for cyclomatic
 * complexity), as the server never sees the repository. A vulnerable dependency shows its
 * dependency paths instead: how it gets into the project. Users dismiss the finding's issue
 * (false positive or won't fix) here, and reopen it.
 */
@Component({
  selector: 'app-finding-page',
  imports: [
    WhenPipe,
    SkeletonComponent,
    PageErrorComponent,
    LowerCasePipe,
    RouterLink,
    CodeViewerComponent,
    ComplexityBreakdownComponent,
    IconComponent,
    PageHeaderComponent,
    SeverityBadgeComponent,
    ShortShaPipe,
    DismissalReasonPipe,
    FindingKindPipe,
    PackageRefPipe,
  ],
  templateUrl: './finding-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '(document:keydown)': 'onKeydown($event)' },
})
export class FindingPageComponent {
  private readonly service = inject(AnalysesService);
  private readonly dialog = inject(Dialog);
  private readonly dialogs = inject(DialogService);
  private readonly toasts = inject(ToastService);
  private readonly router = inject(Router);

  /** Route parameters. */
  readonly projectId = input('');
  readonly analysisId = input.required<string>();
  readonly findingId = input.required<string>();
  /** Query parameters: the filter of the list the finding was opened from. */
  readonly tab = input<string | undefined>();
  readonly severity = input(undefined, { transform: toSeverity });
  readonly ruleId = input<string | undefined>();
  readonly newOnly = input(false, { transform: booleanAttribute });
  readonly existingOnly = input(false, { transform: booleanAttribute });
  readonly dismissed = input(undefined, { transform: toDismissed });
  /** Only the issues failing the gate (ADR 0070); kept as given so the link back restores the list. */
  readonly blocking = input(undefined, { transform: toBlocking });
  /** Search, order and grouping of the list (ADR 0058); kept so the link back to the list restores them. */
  readonly q = input<string | undefined>();
  readonly order = input(undefined, { transform: toFindingSort });
  readonly groupBy = input('auto', { transform: toFindingGroupBy });
  readonly page = input(1, { transform: (v: unknown) => Math.max(1, numberAttribute(v, 1)) });

  protected readonly detail = this.service.finding(this.analysisId, this.findingId);
  private readonly projectMenuName = nameProjectMenu(() => {
    const d = this.detail.hasValue() ? this.detail.value() : undefined;
    return d && { id: d.projectId, name: d.projectName };
  });
  private readonly tabTitle = pageTitle(this.detail, (d) => [
    this.rule()?.name ?? d.finding.ruleId,
    d.projectName,
  ]);
  private readonly rules = inject(RulesService).rules();

  /** The rule that reported the finding; null for dependency advisories and rules no plugin describes. */
  protected readonly rule = computed(() => {
    const d = this.detail.value();
    return d ? (this.rules.value().find((r) => r.id === d.finding.ruleId) ?? null) : null;
  });

  /** The tab of the analysis page the list is on: the finding's own category's, unless the query says. */
  private readonly listTab = computed(() => {
    const tab = this.tab();
    if (tab === 'findings' || tab === 'code-smells' || tab === 'hotspots' || tab === 'advisories') {
      return tab;
    }
    const finding = this.detail.value()?.finding;
    if (finding?.kind === 'Sca') return 'advisories';
    if (finding?.isSecurityHotspot) return 'hotspots';
    return finding?.isCodeSmell ? 'code-smells' : 'findings';
  });

  /** As on the analysis page: blocking issues of several categories are one list. */
  private readonly allCategories = computed(() => {
    const analysis = this.detail.value()?.analysis;
    return (
      this.blocking() === true &&
      this.listTab() === 'findings' &&
      !!analysis &&
      blockingSpansCategories(analysis)
    );
  });

  private readonly listFilter = computed<FindingFilter>(() => {
    const tab = this.listTab();
    const category: FindingCategory = tab === 'findings' ? 'code' : tab;
    const all = this.allCategories();
    return {
      kinds: all ? undefined : kindsOf(category),
      hotspot: all ? undefined : hotspotOf(category),
      codeSmell: all ? undefined : codeSmellOf(category),
      severity: this.severity(),
      ruleId: this.ruleId() || undefined,
      newOnly: this.newOnly(),
      existingOnly: this.existingOnly(),
      dismissed: this.dismissed(),
      blocking: this.blocking() === true,
      q: this.q() || undefined,
      sort: this.order(),
      page: this.page(),
    };
  });

  // The list waits for the finding, whose kind decides which list it is on.
  private readonly list = this.service.findings(
    computed(() => (this.detail.hasValue() ? this.analysisId() : undefined)),
    this.listFilter,
  );

  /** Where the finding is in its list page; null while loading, or when it is not on that page. */
  private readonly position = computed(() => {
    if (!this.list.hasValue()) return null;
    const result = this.list.value();
    const index = result.items.findIndex((f) => String(f.id) === this.findingId());
    return index < 0 ? null : { result, index };
  });

  // At the edge of a page, the neighbour is on the page before or after.
  private readonly previousPage = computed(() => {
    const p = this.position();
    return p && p.index === 0 && p.result.page > 1 ? p.result.page - 1 : undefined;
  });
  private readonly nextPage = computed(() => {
    const p = this.position();
    return p &&
      p.index === p.result.items.length - 1 &&
      p.result.page * p.result.pageSize < p.result.total
      ? p.result.page + 1
      : undefined;
  });
  private readonly previousList = this.service.findings(
    computed(() => (this.previousPage() ? this.analysisId() : undefined)),
    computed(() => ({ ...this.listFilter(), page: this.previousPage() ?? 1 })),
  );
  private readonly nextList = this.service.findings(
    computed(() => (this.nextPage() ? this.analysisId() : undefined)),
    computed(() => ({ ...this.listFilter(), page: this.nextPage() ?? 1 })),
  );

  /** "3 of 48": the finding's place in its list. */
  protected readonly place = computed(() => {
    const p = this.position();
    return p
      ? { index: (p.result.page - 1) * p.result.pageSize + p.index + 1, total: p.result.total }
      : null;
  });

  protected readonly previous = computed<FindingNeighbour | null>(() => {
    const p = this.position();
    if (!p) return null;
    if (p.index > 0) return this.neighbour(p.result.items[p.index - 1], p.result.page);
    const page = this.previousPage();
    if (!page || !this.previousList.hasValue()) return null;
    const items = this.previousList.value().items;
    return items.length ? this.neighbour(items.at(-1)!, page) : null;
  });

  protected readonly next = computed<FindingNeighbour | null>(() => {
    const p = this.position();
    if (!p) return null;
    if (p.index < p.result.items.length - 1) {
      return this.neighbour(p.result.items[p.index + 1], p.result.page);
    }
    const page = this.nextPage();
    if (!page || !this.nextList.hasValue()) return null;
    const items = this.nextList.value().items;
    return items.length ? this.neighbour(items[0], page) : null;
  });

  /** The list's filter as the analysis page's query string, at `page`. */
  protected listParams(page: number): Params {
    const filter = this.listFilter();
    return {
      tab: this.listTab(),
      severity: filter.severity ?? null,
      ruleId: filter.ruleId ?? null,
      newOnly: filter.newOnly ? true : null,
      existingOnly: filter.existingOnly ? true : null,
      dismissed: filter.dismissed ?? null,
      blocking: this.blocking() ?? null,
      ...listQueryParams({ ...filter, groupBy: this.groupBy() }),
      page: page > 1 ? page : null,
    };
  }

  /** `j` opens the next finding of the list and `k` the previous one, as in most review tools. */
  private readonly shortcuts = useShortcuts([
    { keys: ['j'], action: 'Next finding' },
    { keys: ['k'], action: 'Previous finding' },
  ]);
  private readonly heading = viewChild<ElementRef<HTMLElement>>('heading');
  /** Set by `j`/`k`: once the next finding shows, focus goes to its heading, so readers hear it. */
  private focusHeading = false;
  private readonly headingFocus = afterRenderEffect(() => {
    const heading = this.heading()?.nativeElement;
    const shown = this.detail.hasValue() ? this.detail.value()?.finding.id : undefined;
    if (!heading || !this.focusHeading || String(shown) !== String(this.findingId())) return;
    this.focusHeading = false;
    heading.focus();
  });

  protected onKeydown(event: KeyboardEvent): void {
    if (!isShortcutKey(event)) return;
    if (event.key !== 'j' && event.key !== 'k') return;
    const target = event.key === 'j' ? this.next() : this.previous();
    if (!target) return;
    event.preventDefault();
    this.focusHeading = true;
    void this.router.navigate(
      [
        '/projects',
        this.detail.value()!.projectId,
        'analyses',
        target.analysisId,
        'findings',
        target.id,
      ],
      {
        queryParams: this.listParams(target.page),
      },
    );
  }

  private neighbour(item: FindingItem, page: number): FindingNeighbour {
    return { id: item.id, analysisId: item.analysisId ?? this.analysisId(), page };
  }
  protected readonly busy = signal(false);
  protected readonly actionError = signal<string | null>(null);
  protected readonly activeKind = signal<string | null>(null);
  protected readonly focusLine = signal<{ readonly line: number; readonly nonce: number } | null>(
    null,
  );

  constructor() {
    effect(() => {
      this.analysisId();
      this.findingId();
      this.activeKind.set(null);
      this.focusLine.set(null);
    });
  }

  protected readonly highlight = computed(() => {
    const d = this.detail.value();
    const line = d?.finding.line;
    return line ? { start: line, end: Math.max(line, d.endLine ?? line) } : null;
  });

  protected readonly annotations = computed<readonly CodeAnnotation[]>(() => {
    const complexity = this.detail.value()?.complexity;
    if (!complexity) return [];
    const activeKind = this.activeKind();
    const selectedLine = this.focusLine()?.line ?? null;
    let running = complexity.base ?? 1;
    return complexity.points.map((p) => {
      const weight = p.weight ?? 1;
      running += weight;
      const overLimit = complexity.maximum > 0 && running > complexity.maximum;
      return {
        line: p.line,
        column: p.column,
        length: tokenLength(p.kind),
        label: p.kind,
        tooltip: `+${weight} (${p.kind}) · sum ${running}`,
        active:
          (activeKind !== null && p.kind === activeKind) ||
          (selectedLine !== null && p.line === selectedLine),
        overLimit,
      };
    });
  });

  private readonly complexityLines = computed(() => {
    const complexity = this.detail.value()?.complexity;
    if (!complexity) return [];
    const activeKind = this.activeKind();
    const selectedLine = this.focusLine()?.line ?? null;

    const byLine = new Map<
      number,
      { kinds: string[]; added: number; running: number; active: boolean }
    >();
    let running = complexity.base ?? 1;
    for (const p of complexity.points) {
      const weight = p.weight ?? 1;
      running += weight;
      const isActive =
        (activeKind !== null && p.kind === activeKind) ||
        (selectedLine !== null && p.line === selectedLine);
      const entry = byLine.get(p.line);
      if (entry) {
        entry.kinds.push(p.kind);
        entry.added += weight;
        entry.running = running;
        entry.active = entry.active || isActive;
      } else {
        byLine.set(p.line, { kinds: [p.kind], added: weight, running, active: isActive });
      }
    }

    return [...byLine.entries()].map(([line, group]) => ({
      line,
      kinds: group.kinds,
      added: group.added,
      running: group.running,
      overLimit: complexity.maximum > 0 && group.running > complexity.maximum,
      active: group.active,
    }));
  });

  protected readonly gutterBadges = computed<readonly CodeGutterBadge[]>(() =>
    this.complexityLines().map((group) => ({
      line: group.line,
      text: `+${group.added}`,
      tooltip: `+${group.added} (${group.kinds.join(', ')}) · sum ${group.running}`,
      overLimit: group.overLimit,
      active: group.active,
    })),
  );

  protected readonly lineBadges = computed<readonly CodeLineBadge[]>(() => {
    const d = this.detail.value();
    const complexity = d?.complexity;
    if (!d || !complexity) return [];
    const base = complexity.base ?? 1;
    const selectedLine = this.focusLine()?.line ?? null;
    const baseLine = d.finding.line ?? d.snippet?.startLine ?? null;
    const groups = this.complexityLines();

    const badges: CodeLineBadge[] = [];
    if (base > 0 && baseLine !== null && !groups.some((group) => group.line === baseLine)) {
      badges.push({
        line: baseLine,
        text: `  · ${base} (base)`,
        overLimit: complexity.maximum > 0 && base > complexity.maximum,
        active: selectedLine !== null && selectedLine === baseLine,
      });
    }

    for (const group of groups) {
      const labels = group.kinds.join(', ');
      const prefix = base > 0 && group.line === baseLine ? `${base} (base) + ` : '+';
      badges.push({
        line: group.line,
        text: `  · ${prefix}${group.added} (${labels}) · sum ${group.running}`,
        overLimit: group.overLimit,
        active: group.active,
      });
    }

    return badges;
  });

  protected readonly location = computed(() => {
    const d = this.detail.value();
    if (!d) return '';
    const { filePath, line } = d.finding;
    if (!line) return filePath;
    return d.endLine && d.endLine > line
      ? `${filePath}:${line}-${d.endLine}`
      : `${filePath}:${line}`;
  });

  protected snippetEndLine(snippet: CodeSnippet): number {
    return snippet.startLine + snippet.text.split('\n').length - 1;
  }

  protected jumpToLine(line: number): void {
    this.focusLine.update((current) => ({ line, nonce: (current?.nonce ?? 0) + 1 }));
  }

  protected async dismiss(): Promise<void> {
    const d = this.detail.value();
    if (!d) return;
    this.actionError.set(null);
    const ref = this.dialog.open<IssueDismissal, DismissDialogData>(DismissDialogComponent, {
      data: { analysisId: this.analysisId(), finding: d.finding },
      ariaLabelledBy: 'dismiss-dialog-title',
    });
    const dismissal = await firstValueFrom(ref.closed);
    if (dismissal) {
      this.setDismissal(dismissal);
      this.toasts.show('Finding dismissed. It no longer counts from the branch’s next scan.');
    }
  }

  protected async reopen(): Promise<void> {
    const d = this.detail.value();
    if (!d) return;
    const confirmed = await this.dialogs.confirm({
      title: 'Reopen this finding?',
      message:
        'It counts as an open issue again, and fails the quality gate when new on a later scan.',
      confirmLabel: 'Reopen',
    });
    if (!confirmed) return;
    this.busy.set(true);
    this.actionError.set(null);
    try {
      await this.service.reopen(this.analysisId(), d.finding.id);
      this.setDismissal(null);
      this.toasts.show('Finding reopened.');
    } catch (error) {
      this.actionError.set(apiErrorMessage(error, 'The finding could not be reopened.'));
    } finally {
      this.busy.set(false);
    }
  }

  private setDismissal(dismissal: IssueDismissal | null): void {
    this.detail.value.update((d) => d && { ...d, finding: { ...d.finding, dismissal } });
  }
}

function tokenLength(kind: string): number {
  if (kind === '?:') return 1;
  if (kind === 'switch arm' || kind === 'recursion') return 1;
  return kind.length;
}
