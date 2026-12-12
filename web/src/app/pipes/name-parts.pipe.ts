import { Pipe, PipeTransform } from '@angular/core';

/**
 * Splits a dotted or scoped name ("System.Text.Encodings.Web", "@angular/core") after each `.`, `/`
 * and `-`, so a template can put `<wbr>` between the parts: narrow columns then wrap at a separator
 * instead of in the middle of a word, and copying the name still gives it unchanged.
 */
@Pipe({ name: 'nameParts' })
export class NamePartsPipe implements PipeTransform {
  transform(name: string | null | undefined): string[] {
    return name ? (name.match(/[^./-]*(?:[./-]+|$)/g) ?? []).filter((part) => part !== '') : [];
  }
}
