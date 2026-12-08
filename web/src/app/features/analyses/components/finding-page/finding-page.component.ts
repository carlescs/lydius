import { Dialog } from '@angular/cdk/dialog';
import { DatePipe, LowerCasePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import {
  CodeAnnotation,
  CodeGutterBadge,
  CodeLineBadge,
  CodeViewerComponent,
} from '../../../../components/code-viewer/code-viewer.component';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { apiErrorMessage } from '../../../../services/api.service';
import { DialogService } from '../../../../services/dialog.service';
import { CodeSnippet, IssueDismissal } from '../../models/finding.model';
import { DismissalReasonPipe } from '../../pipes/dismissal-reason.pipe';
import { PackageRefPipe } from '../../pipes/package-ref.pipe';
import { AnalysesService } from '../../services/analyses.service';
import { ComplexityBreakdownComponent } from '../complexity-breakdown/complexity-breakdown.component';
import {
  DismissDialogComponent,
  DismissDialogData,
} from '../dismiss-dialog/dismiss-dialog.component';

/**
 * `/analyses/:analysisId/findings/:findingId`: one finding, with the lines of code it points at.
 * Code comes from the CLI (a few lines around the finding, or the full method for cyclomatic
 * complexity), as the server never sees the repository. A vulnerable dependency shows its
 * dependency paths instead: how it gets into the project. Users dismiss the finding's issue
 * (false positive or won't fix) here, and reopen it.
 */
@Component({
  selector: 'app-finding-page',
  imports: [
    DatePipe,
    LowerCasePipe,
    RouterLink,
    CodeViewerComponent,
    ComplexityBreakdownComponent,
    SeverityBadgeComponent,
    ShortShaPipe,
    DismissalReasonPipe,
    PackageRefPipe,
  ],
  templateUrl: './finding-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FindingPageComponent {
  private readonly service = inject(AnalysesService);
  private readonly dialog = inject(Dialog);
  private readonly dialogs = inject(DialogService);

  /** Route parameters. */
  readonly analysisId = input.required<string>();
  readonly findingId = input.required<string>();

  protected readonly detail = this.service.finding(this.analysisId, this.findingId);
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
    return complexity.points.map((p, index) => {
      const running = index + 2;
      const overLimit = complexity.maximum > 0 && running > complexity.maximum;
      return {
        line: p.line,
        column: p.column,
        length: tokenLength(p.kind),
        label: p.kind,
        tooltip: `+1 (${p.kind}) · sum ${running}`,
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

    const byLine = new Map<number, { kinds: string[]; running: number; active: boolean }>();
    complexity.points.forEach((p, index) => {
      const running = index + 2;
      const isActive =
        (activeKind !== null && p.kind === activeKind) ||
        (selectedLine !== null && p.line === selectedLine);
      const entry = byLine.get(p.line);
      if (entry) {
        entry.kinds.push(p.kind);
        entry.running = running;
        entry.active = entry.active || isActive;
      } else {
        byLine.set(p.line, { kinds: [p.kind], running, active: isActive });
      }
    });

    return [...byLine.entries()].map(([line, group]) => ({
      line,
      kinds: group.kinds,
      running: group.running,
      overLimit: complexity.maximum > 0 && group.running > complexity.maximum,
      active: group.active,
    }));
  });

  protected readonly gutterBadges = computed<readonly CodeGutterBadge[]>(() =>
    this.complexityLines().map((group) => ({
      line: group.line,
      text: `+${group.kinds.length}`,
      tooltip: `+${group.kinds.length} (${group.kinds.join(', ')}) · sum ${group.running}`,
      overLimit: group.overLimit,
      active: group.active,
    })),
  );

  protected readonly lineBadges = computed<readonly CodeLineBadge[]>(() => {
    const d = this.detail.value();
    const complexity = d?.complexity;
    if (!d || !complexity) return [];
    const selectedLine = this.focusLine()?.line ?? null;
    const baseLine = d.finding.line ?? d.snippet?.startLine ?? null;
    const groups = this.complexityLines();

    const badges: CodeLineBadge[] = [];
    if (baseLine !== null && !groups.some((group) => group.line === baseLine)) {
      badges.push({
        line: baseLine,
        text: '  · 1 (base)',
        overLimit: complexity.maximum > 0 && 1 > complexity.maximum,
        active: selectedLine !== null && selectedLine === baseLine,
      });
    }

    for (const group of groups) {
      const labels = group.kinds.join(', ');
      const prefix = group.line === baseLine ? '1 (base) + ' : '+';
      badges.push({
        line: group.line,
        text: `  · ${prefix}${group.kinds.length} (${labels}) · sum ${group.running}`,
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
  if (kind === 'switch arm') return 1;
  return kind.length;
}
