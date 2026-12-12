import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { ToastService } from '../../services/toast.service';
import { IconComponent } from '../icon/icon.component';

/** A small icon button that copies `value` (a commit SHA, a fingerprint) and says so in a toast. */
@Component({
  selector: 'app-copy-button',
  imports: [IconComponent],
  templateUrl: './copy-button.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CopyButtonComponent {
  private readonly toasts = inject(ToastService);

  readonly value = input.required<string>();
  /** What is copied, for the button's name and the toast, e.g. "commit SHA". */
  readonly label = input.required<string>();

  protected async copy(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.value());
      this.toasts.show(`Copied the ${this.label()}.`);
    } catch {
      // No clipboard access (e.g. plain HTTP).
      this.toasts.show(`Could not copy the ${this.label()}.`, 'error');
    }
  }
}
