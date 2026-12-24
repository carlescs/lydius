import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { apiErrorMessage } from '../../../../services/api.service';
import { DismissalReason, IssueDismissal } from '../../models/finding.model';
import { AnalysesService } from '../../services/analyses.service';

/** What the dialog needs: the findings to dismiss, all of the analysis given. */
export interface DismissDialogData {
  readonly analysisId: string;
  readonly findingIds: readonly number[];
}

export const MAX_DISMISSAL_COMMENT_LENGTH = 1000;

/**
 * Dismisses the issues of one or more findings as a false positive or won't fix, with an optional comment.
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

  protected readonly count = this.data.findingIds.length;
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
        await this.analyses.dismiss(this.data.analysisId, this.data.findingIds, reason, comment),
      );
    } catch (error) {
      this.error.set(
        apiErrorMessage(
          error,
          this.count === 1
            ? 'The finding could not be dismissed.'
            : 'The findings could not be dismissed.',
        ),
      );
    } finally {
      this.submitting.set(false);
    }
  }
}
