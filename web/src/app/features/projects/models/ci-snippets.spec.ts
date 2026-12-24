import { CiService, ciServiceOf, ciSnippets } from './ci-snippets';

describe('ciSnippets', () => {
  it('fills in the server and the main branch', () => {
    const snippets = ciSnippets('https://lydius.test', 'trunk');
    for (const snippet of snippets) {
      expect(snippet.code).toContain('https://lydius.test');
      expect(snippet.code).toContain('lydius scan --path .');
    }
    expect(snippets[0].code).toContain("branches: ['trunk']");
    expect(snippets[0].code).toContain('${{ secrets.LYDIUS_TOKEN }}');
  });

  it.each<[string | null, CiService]>([
    ['https://github.com/acme/app', 'github'],
    ['https://gitlab.acme.test/app', 'gitlab'],
    ['https://dev.azure.com/acme/_git/app', 'azure'],
    ['https://git.acme.test/app', 'other'],
    [null, 'github'],
  ])('guesses the CI service of %s', (url, service) => {
    expect(ciServiceOf(url)).toBe(service);
  });
});
