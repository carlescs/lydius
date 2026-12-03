import { PackageRefPipe } from './package-ref.pipe';

describe('PackageRefPipe', () => {
  const pipe = new PackageRefPipe();

  it('joins name and version like npm', () => {
    expect(pipe.transform({ name: '@acme/widgets', version: '2.1.0' })).toBe('@acme/widgets@2.1.0');
  });

  it('shows only the name of a local project', () => {
    expect(pipe.transform({ name: 'My.Library', version: null })).toBe('My.Library');
  });
});
