// Runs git by absolute path, looked up in fixed system directories rather than through PATH, so a writable directory
// on PATH can't substitute another binary. LYDIUS_GIT overrides the lookup (e.g. Git for Windows).
import { execFileSync } from 'node:child_process';
import { existsSync } from 'node:fs';

const CANDIDATES = ['/usr/bin/git', '/usr/local/bin/git', '/opt/homebrew/bin/git'];

let resolved = null;

export function gitPath() {
  resolved ??= process.env.LYDIUS_GIT || CANDIDATES.find(path => existsSync(path));
  if (!resolved) throw new Error(`git not found in ${CANDIDATES.join(', ')}; set LYDIUS_GIT to its full path`);
  return resolved;
}

/** Runs git with the given arguments and returns its trimmed standard output. */
export function git(...args) {
  return execFileSync(gitPath(), args, { encoding: 'utf8' }).trim();
}
