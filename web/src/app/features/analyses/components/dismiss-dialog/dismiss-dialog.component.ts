import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { apiErrorMessage } from '../../../../services/api.service';
import { DismissalReason, FindingItem, IssueDismissal } from '../../models/finding.model';
import { AnalysesService } from '../../services/analyses.service';

/** What the dialog needs: the finding and the analysis it was opened from. */
export interface DismissDialogData {
  readonly analysisId: string;
  readonly finding: FindingItem;
}

export const MAX_DISMISSAL_COMMENT_LENGTH = 1000;

/**
 * Dismisses a finding's issue as a false positive or won't fix, with an optional comment.
 * Closes with the dismissal once saved; errors stay in the dialog.
 */
@Component({
  selector: 'app-dismiss-dialog',
  imports: [ReactiveFormsModule],
  templateUrl: './dismiss-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'dialog-panel' },
})
export class DismissDialogComponent {
  private readonly analyses = inject(AnalysesService);
  protected readonly ref = inject<DialogRef<IssueDismissal>>(DialogRef);
  protected readonly data = inject<DismissDialogData>(DIALOG_DATA);

  protected readonly maxCommentLength = MAX_DISMISSAL_COMMENT_LENGTH;
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    reason: ['FalsePositive' as DismissalReason, Validators.required],
    comment: ['', Validators.maxLength(MAX_DISMISSAL_COMMENT_LENGTH)],
  });

  protected async save(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.submitting.set(true);
    this.error.set(null);
    try {
      const { reason, comment } = this.form.getRawValue();
      this.ref.close(
        await this.analyses.dismiss(this.data.analysisId, this.data.finding.id, reason, comment),
      );
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'The finding could not be dismissed.'));
    } finally {
      this.submitting.set(false);
    }
  }
}
