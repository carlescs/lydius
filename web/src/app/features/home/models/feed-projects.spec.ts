import { feedProjects } from './feed-projects';
import { AffectedProject } from './overview.model';

describe('feedProjects', () => {
  const affected = (projectId: string, findingId: number, version: string): AffectedProject => ({
    projectId,
    projectName: projectId,
    analysisId: 'a',
    findingId,
    message: '',
    isNew: findingId === 2,
    filePath: 'package-lock.json',
    packages: [{ name: 'qs', version }],
  });

  it('names each project once, with its first packages and a count of the rest', () => {
    const [alpha, beta] = feedProjects([
      affected('alpha', 1, '1.0.0'),
      affected('beta', 9, '1.0.0'),
      affected('alpha', 2, '1.0.1'),
      affected('alpha', 3, '1.0.1'),
      affected('alpha', 4, '1.0.2'),
    ]);
    expect(alpha.packages).toBe('qs 1.0.0, qs 1.0.1 and 1 more');
    expect(alpha.finding).toBeUndefined();
    expect(alpha.isNew).toBe(true);
    expect(beta).toMatchObject({ packages: 'qs 1.0.0', isNew: false });
    expect(beta.finding?.findingId).toBe(9);
  });
});
