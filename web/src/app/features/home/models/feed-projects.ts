import { AffectedProject } from './overview.model';

/** A project an advisory is open in, once, however many packages and lockfiles bring it. */
export interface FeedProject {
  readonly projectId: string;
  readonly projectName: string;
  /** Its only finding of the advisory; undefined when it has several. */
  readonly finding: AffectedProject | undefined;
  /** "lodash 4.17.19, lodash 4.17.20 and 3 more". */
  readonly packages: string;
  readonly isNew: boolean;
}

/** Installed packages named for a project before the rest are counted. */
const PACKAGES_NAMED = 2;

export function feedProjects(affected: readonly AffectedProject[]): FeedProject[] {
  const byProject = new Map<string, AffectedProject[]>();
  for (const a of affected) byProject.set(a.projectId, [...(byProject.get(a.projectId) ?? []), a]);
  return [...byProject.values()].map((findings) => {
    const packages = [
      ...new Set(findings.flatMap((f) => f.packages.map((p) => `${p.name} ${p.version}`))),
    ];
    const rest = packages.length - PACKAGES_NAMED;
    return {
      projectId: findings[0].projectId,
      projectName: findings[0].projectName,
      finding: findings.length === 1 ? findings[0] : undefined,
      packages:
        packages.slice(0, PACKAGES_NAMED).join(', ') + (rest > 0 ? ` and ${rest} more` : ''),
      isNew: findings.some((f) => f.isNew),
    };
  });
}
