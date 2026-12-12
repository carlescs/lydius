import { NamePartsPipe } from './name-parts.pipe';

describe('NamePartsPipe', () => {
  const pipe = new NamePartsPipe();

  it('splits after separators and keeps every character', () => {
    expect(pipe.transform('System.Text.Encodings.Web')).toEqual([
      'System.',
      'Text.',
      'Encodings.',
      'Web',
    ]);
    expect(pipe.transform('@angular/core')).toEqual(['@angular/', 'core']);
    expect(pipe.transform('left-pad')).toEqual(['left-', 'pad']);
    expect(pipe.transform('lodash')).toEqual(['lodash']);
    expect(pipe.transform(null)).toEqual([]);
  });
});
