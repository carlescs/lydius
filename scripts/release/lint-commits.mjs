#!/usr/bin/env node
// Checks commit messages against Conventional Commits.
//   node scripts/release/lint-commits.mjs --range <from>..<to>   (CI)
//   node scripts/release/lint-commits.mjs --message-file <path>  (git commit-msg hook)
//   PR_TITLE=... PR_NUMBER=... node scripts/release/lint-commits.mjs --pr-title  (CI, pull requests)
import { readFileSync } from 'node:fs';
import { lintMessage, lintPrTitle } from './conventional.mjs';
import { git } from './git.mjs';

const i = name => process.argv.indexOf(`--${name}`);

if (i('pr-title') !== -1) {
  // Read from the environment so the title is never interpolated into a shell command.
  const title = process.env.PR_TITLE ?? '';
  const problems = lintPrTitle(title, process.env.PR_NUMBER ?? '0');
  if (problems.length === 0) {
    console.log(`✔ PR title follows Conventional Commits: "${title}"`);
    process.exit(0);
  }
  console.error(`✖ PR title: "${title}"`);
  for (const p of problems) console.error(`    ${p}`);
  console.error('\nPull requests are squash-merged, so the title becomes the commit on main. Edit the title to fix this check.');
  console.error('Examples: "feat(sca): add pnpm lockfiles", "fix(cli): handle detached HEAD", "feat!: drop PostgreSQL 16".');
  process.exit(1);
}
const messages = [];

if (i('message-file') !== -1) {
  const text = readFileSync(process.argv[i('message-file') + 1], 'utf8')
    .split('\n').filter(l => !l.startsWith('#')).join('\n').trim();
  messages.push({ sha: 'new commit', message: text });
} else if (i('range') !== -1) {
  const range = process.argv[i('range') + 1];
  const raw = git('log', range, '--no-merges', '--format=%H%x1f%B%x1e');
  for (const entry of raw.split('\x1e').map(s => s.trim()).filter(Boolean)) {
    const [sha, message = ''] = entry.split('\x1f');
    messages.push({ sha: sha.slice(0, 7), message: message.trim() });
  }
} else {
  console.error('Usage: lint-commits.mjs --range <from>..<to> | --message-file <path> | --pr-title');
  process.exit(2);
}

let failed = 0;
for (const { sha, message } of messages) {
  const problems = lintMessage(message);
  if (problems.length === 0) continue;
  failed++;
  console.error(`✖ ${sha}: "${message.split('\n')[0]}"`);
  for (const p of problems) console.error(`    ${p}`);
}

if (failed > 0) {
  console.error(`\n${failed} commit message(s) do not follow Conventional Commits (https://www.conventionalcommits.org).`);
  console.error('Examples: "feat(sca): add pnpm lockfiles", "fix(cli): handle detached HEAD", "feat!: drop PostgreSQL 16".');
  process.exit(1);
}
console.log(`✔ ${messages.length} commit message(s) follow Conventional Commits`);
