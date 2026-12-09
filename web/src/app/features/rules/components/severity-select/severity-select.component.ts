import { CdkConnectedOverlay, CdkOverlayOrigin, ConnectedPosition } from '@angular/cdk/overlay';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { IconComponent } from '../../../../components/icon/icon.component';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { SEVERITIES, Severity } from '../../../../models/analysis.model';

/** One entry of the list: a severity, or null for "no override". */
interface SeverityOption {
  readonly value: Severity | null;
  /** The severity the badge shows: the option's, or the fallback for "no override". */
  readonly shown: Severity;
}

const POSITIONS: ConnectedPosition[] = [
  { originX: 'start', originY: 'bottom', overlayX: 'start', overlayY: 'top', offsetY: 4 },
  { originX: 'start', originY: 'top', overlayX: 'start', overlayY: 'bottom', offsetY: -4 },
];

/**
 * Picks the severity a rule's findings get (ADR 0048), each option in its severity's colour. The
 * first option leaves the rule's severity to what it falls back to (the rule's own, or for a
 * project the server-wide one), and so rolls back an override.
 *
 * A select-only combobox (WAI-ARIA APG): focus stays on the button, which points at the active
 * option; arrows, Home and End move, Enter or Space picks, Escape and Tab close. A native
 * `<select>` cannot colour its options in every browser.
 */
@Component({
  selector: 'app-severity-select',
  imports: [CdkConnectedOverlay, CdkOverlayOrigin, IconComponent, SeverityBadgeComponent],
  templateUrl: './severity-select.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SeveritySelectComponent {
  readonly ruleId = input.required<string>();
  readonly ruleName = input.required<string>();
  /** The override, or null when there is none. */
  readonly value = input<Severity | null>(null);
  /** The severity the rule gets without an override. */
  readonly fallback = input.required<Severity>();
  /** What the first option says it does: "Default" (the rule's own) or "Inherit" (the server-wide one). */
  readonly fallbackLabel = input('Default');
  readonly disabled = input(false);
  /** A new override; null rolls back to the fallback. */
  readonly valueChange = output<Severity | null>();

  private readonly button = viewChild.required<ElementRef<HTMLButtonElement>>('button');

  protected readonly positions = POSITIONS;
  protected readonly open = signal(false);
  /** Index of the option the keyboard is on while the list is open. */
  protected readonly active = signal(0);

  protected readonly id = computed(
    () => `severity-${this.ruleId().replace(/[^A-Za-z0-9_-]/g, '-')}`,
  );
  protected readonly options = computed<SeverityOption[]>(() => [
    { value: null, shown: this.fallback() },
    ...SEVERITIES.map((severity) => ({ value: severity, shown: severity })),
  ]);
  protected readonly selectedIndex = computed(() =>
    Math.max(
      0,
      this.options().findIndex((option) => option.value === this.value()),
    ),
  );
  protected readonly shown = computed(() => this.value() ?? this.fallback());

  protected optionId(index: number): string {
    return `${this.id()}-option-${index}`;
  }

  protected toggle(): void {
    if (this.open()) {
      this.close();
    } else {
      this.show();
    }
  }

  protected onKeydown(event: KeyboardEvent): void {
    const last = this.options().length - 1;
    if (!this.open()) {
      if (['ArrowDown', 'ArrowUp', 'Enter', ' ', 'Home', 'End'].includes(event.key)) {
        event.preventDefault();
        this.show();
        if (event.key === 'Home') {
          this.active.set(0);
        } else if (event.key === 'End') {
          this.active.set(last);
        }
      }
      return;
    }

    switch (event.key) {
      case 'ArrowDown':
        this.active.set(Math.min(last, this.active() + 1));
        break;
      case 'ArrowUp':
        this.active.set(Math.max(0, this.active() - 1));
        break;
      case 'Home':
        this.active.set(0);
        break;
      case 'End':
        this.active.set(last);
        break;
      case 'Enter':
      case ' ':
        this.pick(this.active());
        break;
      case 'Escape':
        this.close();
        break;
      case 'Tab':
        this.open.set(false); // let focus move on
        return;
      default:
        return;
    }
    event.preventDefault();
  }

  protected pick(index: number): void {
    const option = this.options()[index];
    if (option.value !== this.value()) {
      this.valueChange.emit(option.value);
    }
    this.close();
  }

  protected close(): void {
    this.open.set(false);
    this.button().nativeElement.focus();
  }

  private show(): void {
    this.active.set(this.selectedIndex());
    this.open.set(true);
  }
}
