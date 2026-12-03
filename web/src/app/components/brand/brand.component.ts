import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

/** The Lydius mark and name, linking home. */
@Component({
  selector: 'app-brand',
  imports: [RouterLink],
  templateUrl: './brand.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BrandComponent {
  /** Show the mark only (the name stays for screen readers). */
  readonly compact = input(false);
}
