import { Dialog } from '@angular/cdk/dialog';
import { DatePipe, LowerCasePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { CodeViewerComponent } from '../../../../components/code-viewer/code-viewer.component';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { apiErrorMessage } from '../../../../services/api.service';
import { DialogService } from '../../../../services/dialog.service';
import { IssueDismissal } from '../../models/finding.model';
import { DismissalReasonPipe } from '../../pipes/dismissal-reason.pipe';
import { PackageRefPipe } from '../../pipes/package-ref.pipe';
import { AnalysesService } from '../../services/analyses.service';
import {
  DismissDialogComponent,
  DismissDialogData,
} from '../dismiss-dialog/dismiss-dialog.component';

/**
 * `/analyses/:analysisId/findings/:findingId`: one finding, with the lines of code it points at.
 * Code comes from the CLI (a few lines around the finding), as the server never sees the repository.
 * A vulnerable dependency shows its dependency paths instead: how it gets into the project.
 * Users dismiss the finding's issue (false positive or won't fix) here, and reopen it.
 */
@Component({
  selector: 'app-finding-page',
  imports: [
    DatePipe,
    LowerCasePipe,
    RouterLink,
    CodeViewerComponent,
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

  protected readonly highlight = computed(() => {
    const d = this.detail.value();
    const line = d?.finding.line;
    return line ? { start: line, end: Math.max(line, d.endLine ?? line) } : null;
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
