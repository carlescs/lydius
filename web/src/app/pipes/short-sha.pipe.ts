import { Pipe, PipeTransform } from '@angular/core';

/** Shortens a commit SHA to its first seven characters, like `git log --oneline`. */
@Pipe({ name: 'shortSha' })
export class ShortShaPipe implements PipeTransform {
  transform(sha: string | null | undefined, length = 7): string {
    return sha ? sha.slice(0, length) : '';
  }
}
