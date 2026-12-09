import { Pipe, PipeTransform } from '@angular/core';

/** A coverage percentage as the server rounds it ("81.2%"), or "–" when there was nothing to cover. */
@Pipe({ name: 'coveragePercent' })
export class CoveragePercentPipe implements PipeTransform {
  transform(percent: number | null | undefined): string {
    return percent === null || percent === undefined ? '–' : `${Math.round(percent * 10) / 10}%`;
  }
}
