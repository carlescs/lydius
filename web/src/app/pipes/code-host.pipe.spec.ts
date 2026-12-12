import { CodeHostPipe } from './code-host.pipe';

describe('CodeHostPipe', () => {
  const pipe = new CodeHostPipe();

  it('names GitHub, GitLab and other hosts', () => {
    expect(pipe.transform('https://github.com/acme/app/pull/4')).toBe('GitHub');
    expect(pipe.transform('https://gitlab.com/acme/app/-/merge_requests/4')).toBe('GitLab');
    expect(pipe.transform('https://gitlab.acme.dev/app/-/merge_requests/4')).toBe('GitLab');
    expect(pipe.transform('https://git.acme.dev/app/pulls/4')).toBe('git.acme.dev');
    expect(pipe.transform('not a url')).toBe('the code host');
  });
});
