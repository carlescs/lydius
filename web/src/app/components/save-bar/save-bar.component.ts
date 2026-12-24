import { booleanAttribute, ChangeDetectionStrategy, Component, input, output } from '@angular/core';

/**
 * The end of a long form: says how much is not saved, and saves or discards it. With changes to
 * save it stays at the bottom of the screen while the form scrolls, so it is the last thing inside the form's container.
 */
@Component({
  selector: 'app-save-bar',
  templateUrl: './save-bar.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'flex flex-col gap-2 rounded-lg border border-line bg-surface px-4 py-3',
    '[class]': "changes() ? 'sticky bottom-4 z-20 shadow-lg' : ''",
  },
})
export class SaveBarComponent {
  /** What is not saved, e.g. "3 rules changed"; empty when nothing is. */
  readonly changes = input.required<string>();
  readonly saveLabel = input('Save');
  readonly saving = input(false, { transform: booleanAttribute });
  /** Why the changes cannot be saved as they are. */
  readonly problem = input<string | null>(null);
  /** Why saving failed. */
  readonly error = input<string | null>(null);

  readonly save = output<void>();
  readonly discard = output<void>();
}
