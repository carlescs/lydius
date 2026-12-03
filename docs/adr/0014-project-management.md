# 0014 — Project management in the dashboard

Status: accepted

## Context

Projects could only be created, and their tokens rotated, through `/api/admin/projects` with a tool such as `curl`. Users and the admin role exist now (ADR 0012), and only admins should manage projects and users.

## Decision

- **Admins only.** Project changes stay under `/api/admin/*` (admin key or signed-in admin). Users who are not admins and anonymous visitors keep read access to the dashboard and see no management controls. The API decides this; hiding the controls is only for clarity.
- **Endpoints** (new: `PATCH` and `DELETE`)
  - `POST /api/admin/projects`: create; returns the CI token once.
  - `PATCH /api/admin/projects/{id}`: name, repository URL, main branch. Fields left out keep their value; an empty repository URL removes it. Names stay unique (409).
  - `POST /api/admin/projects/{id}/token`: new token; the old one stops working.
  - `DELETE /api/admin/projects/{id}`: removes the project with its branches, analyses, findings and issues (cascading foreign keys). There is no undo, so the dashboard asks for confirmation.
- **Changing the main branch** moves the `IsMain` flag to the branch of that name, if it was analyzed already, in the same transaction. New branches then take their baseline from it. Analyses already stored keep the baselines and gates they were computed with.
- **Dashboard.** ~~Admins add projects under **Projects**.~~ Admins add projects under **Settings → Projects** (ADR 0018). The new token is shown once, with a copy button, until dismissed. Each project has a **Settings** page (~~`/projects/{id}/settings`~~ `/settings/projects/{id}` since ADR 0018, linked from the project page for admins) for editing, issuing a new token and deleting.

## Consequences

- Deleting a project is permanent and also revokes its token. Archiving can come later if it is needed.
- Per-project permissions (e.g. project owners who are not admins) are not modelled. Every admin manages every project.
