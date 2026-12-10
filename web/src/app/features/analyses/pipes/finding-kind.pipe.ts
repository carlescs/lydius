import { Pipe, PipeTransform } from '@angular/core';
import { FindingKind } from '../models/finding.model';

const LABELS: Record<FindingKind, string> = {
  Sast: 'Code issue',
  Secret: 'Secret',
  Sca: 'Dependency advisory',
};

/** `Sast` → `Code issue`, `Secret` → `Secret`, `Sca` → `Dependency advisory`. */
@Pipe({ name: 'findingKind' })
export class FindingKindPipe implements PipeTransform {
  transform(kind: FindingKind): string {
    return LABELS[kind] ?? kind;
  }
}
