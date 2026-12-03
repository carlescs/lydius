import { Pipe, PipeTransform } from '@angular/core';
import { PackageRef } from '../models/finding.model';

/** `name@version`, as npm writes it; just the name for a local project, which has no version. */
@Pipe({ name: 'packageRef' })
export class PackageRefPipe implements PipeTransform {
  transform(pkg: PackageRef): string {
    return pkg.version ? `${pkg.name}@${pkg.version}` : pkg.name;
  }
}
