import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ToastService } from '../../services/toast.service';
import { IconComponent } from '../icon/icon.component';

/** The toasts of `ToastService`, stacked at the bottom of the screen; screen readers announce them. */
@Component({
  selector: 'app-toast-outlet',
  imports: [IconComponent],
  templateUrl: './toast-outlet.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ToastOutletComponent {
  protected readonly service = inject(ToastService);
}
