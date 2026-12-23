// Conventional Commits parsing and semantic-version helpers (no dependencies).
// Spec: https://www.conventionalcommits.org/en/v1.0.0/

export const TYPES = ['feat', 'fix', 'perf', 'refactor', 'docs', 'test', 'build', 'ci', 'chore', 'style', 'revert'];

const HEADER = /^(?<type>[a-z]+)(?:\((?<scope>[\w\-./ ]+)\))?(?<breaking>!)?: (?<subject>\S.*)$/;

/** Parses a commit message; returns null when the header is not a Conventional Commit. */
export function parseCommit(message) {
  const [header = '', ...rest] = message.replace(/\r\n/g, '\n').split('\n');
  const m = HEADER.exec(header.trim());
  if (!m || !TYPES.includes(m.groups.type)) return null;
  const body = rest.join('\n');
  return {
    type: m.groups.type,
    scope: m.groups.scope ?? null,
    subject: m.groups.subject.trim(),
    breaking: Boolean(m.groups.breaking) || /^BREAKING[ -]CHANGE: /m.test(body),
    header: header.trim(),
  };
}

/** Commits git itself creates and that we never ask authors to rewrite. */
export function isExempt(message) {
  const header = message.split('\n')[0];
  return /^Merge (branch|pull request|remote-tracking branch) /.test(header) || /^Revert ".*"$/.test(header) || /^(fixup|squash|amend)! /.test(header);
}

/** Problems with a commit message, empty when valid. */
export function lintMessage(message) {
  if (isExempt(message)) return [];
  const header = message.split('\n')[0];
  const problems = [];
  const parsed = parseCommit(message);
  if (!parsed) {
    problems.push(`header must look like "type(scope)?: subject" with type one of ${TYPES.join(', ')}`);
  } else if (/[.]$/.test(parsed.subject)) {
    problems.push('subject must not end with a period');
  }
  if (header.length > 100) problems.push(`header is ${header.length} characters (max 100)`);
  return problems;
}

/**
 * Problems with a pull request title, empty when valid. PRs are squash-merged, and GitHub makes the commit header
 * from the title plus " (#number)", so the length limit counts that suffix. Titles are never exempt.
 */
export function lintPrTitle(title, number) {
  const problems = [];
  const parsed = parseCommit(title.trim());
  if (!parsed) {
    problems.push(`title must look like "type(scope)?: subject" with type one of ${TYPES.join(', ')}`);
  } else if (/[.]$/.test(parsed.subject)) {
    problems.push('subject must not end with a period');
  }
  const header = `${title.trim()} (#${number})`;
  if (header.length > 100) {
    problems.push(`the squash commit "${header}" would have a ${header.length}-character header (max 100); shorten the title by ${header.length - 100}`);
  }
  return problems;
}

export function parseVersion(text) {
  const m = /^v?(\d+)\.(\d+)\.(\d+)(?:-([0-9A-Za-z.-]+))?$/.exec(text.trim());
  if (!m) return null;
  return { major: +m[1], minor: +m[2], patch: +m[3], prerelease: m[4] ?? null };
}

export function formatVersion(v) {
  return `${v.major}.${v.minor}.${v.patch}${v.prerelease ? `-${v.prerelease}` : ''}`;
}

/** Compares two versions per SemVer precedence. */
export function compareVersions(a, b) {
  for (const k of ['major', 'minor', 'patch']) if (a[k] !== b[k]) return a[k] - b[k];
  if (a.prerelease === b.prerelease) return 0;
  if (!a.prerelease) return 1;
  if (!b.prerelease) return -1;
  const pa = a.prerelease.split('.'), pb = b.prerelease.split('.');
  for (let i = 0; i < Math.max(pa.length, pb.length); i++) {
    const order = compareIdentifiers(pa[i], pb[i]);
    if (order !== 0) return order;
  }
  return 0;
}

/** Compares two prerelease identifiers: a missing one sorts first, numbers by value and before text. */
function compareIdentifiers(a, b) {
  if (a === undefined) return -1;
  if (b === undefined) return 1;
  const na = /^\d+$/.test(a), nb = /^\d+$/.test(b);
  if (na && nb && +a !== +b) return +a - +b;
  if (na !== nb) return na ? -1 : 1;
  if (a === b) return 0;
  return a < b ? -1 : 1;
}

const RANK = { none: 0, patch: 1, minor: 2, major: 3 };

function bumpOf(commit) {
  if (commit.breaking) return 'major';
  if (commit.type === 'feat') return 'minor';
  return commit.type === 'fix' || commit.type === 'perf' ? 'patch' : 'none';
}

/**
 * Release type implied by commits: breaking → major, feat → minor, fix/perf → patch, anything else → none.
 * Before 1.0.0, breaking changes bump the minor version (0.x is "anything may change").
 */
export function bumpFromCommits(messages, current) {
  let bump = 'none';
  for (const message of messages) {
    const c = parseCommit(message);
    if (!c) continue;
    const b = bumpOf(c);
    if (RANK[b] > RANK[bump]) bump = b;
  }
  if (bump === 'major' && current.major === 0) bump = 'minor';
  return bump;
}

export function increment(v, bump) {
  switch (bump) {
    case 'major': return { major: v.major + 1, minor: 0, patch: 0, prerelease: null };
    case 'minor': return { major: v.major, minor: v.minor + 1, patch: 0, prerelease: null };
    case 'patch': return { major: v.major, minor: v.minor, patch: v.patch + 1, prerelease: null };
    default: return { ...v, prerelease: null };
  }
}

/** The note's text: the commit's subject after its scope, or its first line when it is not a conventional commit. */
function noteText(commit, message) {
  if (!commit) return message.split('\n')[0];
  const scope = commit.scope ? `**${commit.scope}:** ` : '';
  return `${scope}${commit.subject}`;
}

/** The release notes' groups a commit is listed in; none for changes users do not see. */
function noteGroups(commit) {
  if (!commit) return ['other'];
  const groups = commit.breaking ? ['breaking'] : [];
  if (['feat', 'fix', 'perf'].includes(commit.type)) groups.push(commit.type);
  else if (!['docs', 'test', 'ci', 'chore', 'style', 'build'].includes(commit.type)) groups.push('other');
  return groups;
}

/** Markdown release notes grouped by change type. */
export function releaseNotes(commits, { repoUrl } = {}) {
  const groups = { breaking: [], feat: [], fix: [], perf: [], other: [] };
  for (const { sha, message } of commits) {
    if (isExempt(message)) continue;
    const c = parseCommit(message);
    const short = sha.slice(0, 7);
    const link = repoUrl ? `[${short}](${repoUrl}/commit/${sha})` : short;
    const line = `- ${noteText(c, message)} (${link})`;
    for (const group of noteGroups(c)) groups[group].push(line);
  }

  const sections = [
    ['⚠ Breaking changes', groups.breaking],
    ['Features', groups.feat],
    ['Bug fixes', groups.fix],
    ['Performance', groups.perf],
    ['Other changes', groups.other],
  ].filter(([, lines]) => lines.length > 0);

  return sections.length === 0
    ? '_No user-facing changes._\n'
    : sections.map(([title, lines]) => `### ${title}\n\n${lines.join('\n')}\n`).join('\n');
}
