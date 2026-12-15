import { excludableFolders } from './excludable-folders';

describe('excludableFolders', () => {
  const files = [
    { path: '.claude/skills/a/scripts/live.js', count: 30 },
    { path: '.claude/skills/a/scripts/other.js', count: 6 },
    { path: '.gemini/tools/x.js', count: 4 },
    { path: 'src/Api/One.cs', count: 3 },
    { path: 'src/Web/Two.cs', count: 2 },
    { path: 'README.md', count: 9 },
    { path: 'lib/once.js', count: 1 },
  ];

  it('offers the folders with most findings, without subfolders that add nothing', () => {
    expect(excludableFolders(files, [])).toEqual([
      { pattern: '.claude/', count: 36 },
      { pattern: 'src/', count: 5 },
      { pattern: '.gemini/', count: 4 },
      { pattern: 'src/Api/', count: 3 },
      { pattern: 'src/Web/', count: 2 },
    ]);
  });

  it('leaves out folders already excluded, and files at the root', () => {
    expect(excludableFolders(files, ['.claude/**', 'SRC/']).map((f) => f.pattern)).toEqual([
      '.gemini/',
    ]);
  });

  it('keeps to the maximum', () => {
    expect(excludableFolders(files, [], 2).map((f) => f.pattern)).toEqual(['.claude/', 'src/']);
  });
});
