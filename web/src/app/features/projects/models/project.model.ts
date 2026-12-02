/** A project as returned by `GET /api/projects`. One per repository. */
export interface Project {
  readonly id: string;
  readonly name: string;
  readonly repoUrl: string | null;
  readonly createdAt: string;
}
