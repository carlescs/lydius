import { Pipe, PipeTransform } from '@angular/core';

/**
 * Names where a pull or merge request lives, from its URL: "GitHub", "GitLab", or the host name for
 * other servers, so links can say "Open on GitHub" rather than a generic "Open PR/MR".
 */
@Pipe({ name: 'codeHost' })
export class CodeHostPipe implements PipeTransform {
  transform(url: string | null | undefined): string {
    let host: string;
    try {
      host = new URL(url ?? '').hostname;
    } catch {
      return 'the code host';
    }
    if (host === 'github.com' || host.endsWith('.github.com')) return 'GitHub';
    if (host === 'gitlab.com' || host.split('.').includes('gitlab')) return 'GitLab';
    return host;
  }
}
