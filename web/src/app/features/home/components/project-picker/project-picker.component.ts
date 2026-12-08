import { CdkConnectedOverlay, CdkOverlayOrigin, ConnectedPosition } from '@angular/cdk/overlay';
import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { IconComponent } from '../../../../components/icon/icon.component';

export interface PickerProject {
  readonly id: string;
  readonly name: string;
}

const POSITIONS: ConnectedPosition[] = [
  { originX: 'end', originY: 'bottom', overlayX: 'end', overlayY: 'top', offsetY: 4 },
  { originX: 'end', originY: 'top', overlayX: 'end', overlayY: 'bottom', offsetY: -4 },
];

/**
 * A button that opens a list of projects to show or hide, e.g. in a chart. It only says what the
 * user picked (`hiddenChange`, the whole list of hidden ids); the page saves it.
 */
@Component({
  selector: 'app-project-picker',
  imports: [CdkConnectedOverlay, CdkOverlayOrigin, IconComponent],
  templateUrl: './project-picker.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectPickerComponent {
  /** Every project the user can pick, in the order to list them. */
  readonly projects = input.required<readonly PickerProject[]>();
  /** Ids of the hidden projects; ids of projects not in `projects` are kept as they are. */
  readonly hidden = input.required<readonly string[]>();
  /** Names what is picked, for screen readers: "Projects in the chart". */
  readonly label = input('Projects');

  readonly hiddenChange = output<readonly string[]>();

  protected readonly positions = POSITIONS;
  protected readonly open = signal(false);
  protected readonly hiddenSet = computed(() => new Set(this.hidden()));
  protected readonly shown = computed(
    () => this.projects().filter((p) => !this.hiddenSet().has(p.id)).length,
  );

  protected toggle(id: string, show: boolean): void {
    const hidden = this.hidden().filter((h) => h !== id);
    this.hiddenChange.emit(show ? hidden : [...hidden, id]);
  }

  protected showAll(): void {
    const ids = new Set(this.projects().map((p) => p.id));
    this.hiddenChange.emit(this.hidden().filter((h) => !ids.has(h)));
  }

  protected hideAll(): void {
    const ids = this.projects()
      .map((p) => p.id)
      .filter((id) => !this.hiddenSet().has(id));
    this.hiddenChange.emit([...this.hidden(), ...ids]);
  }
}
