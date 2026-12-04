import { Pipe, PipeTransform } from '@angular/core';
import { DismissalReason } from '../models/finding.model';

/** `FalsePositive` → `False positive`, `WontFix` → `Won’t fix`. */
@Pipe({ name: 'dismissalReason' })
export class DismissalReasonPipe implements PipeTransform {
  transform(reason: DismissalReason): string {
    return reason === 'FalsePositive' ? 'False positive' : 'Won’t fix';
  }
}
