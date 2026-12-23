// Reads the [LydiusRule(...)] attributes from the C# sources, so the website's rules reference
// never needs a hand-kept list (ADR 0055).
import { readdirSync, readFileSync, statSync } from 'node:fs';
import { join } from 'node:path';

export function* csFiles(dir) {
  for (const name of readdirSync(dir)) {
    if (name === 'bin' || name === 'obj' || name === 'node_modules') continue;
    const path = join(dir, name);
    if (statSync(path).isDirectory()) yield* csFiles(path);
    else if (name.endsWith('.cs')) yield path;
  }
}

/** The C# tokens that matter for nesting: whole string literals, or single characters. */
const TOKENS = /"(?:[^"\\]|\\.)*"|[^]/g;

/** How a token changes the nesting depth: 1 when it opens a bracket, -1 when it closes one. */
function nesting(token) {
  if (token === '(' || token === '[') return 1;
  return token === ')' || token === ']' ? -1 : 0;
}

/** Splits attribute arguments on top-level commas, keeping string literals (and `+` joins) intact. */
function splitArgs(text) {
  const args = [];
  let current = '';
  let depth = 0;
  for (const [token] of text.matchAll(TOKENS)) {
    depth += nesting(token);
    if (token === ',' && depth === 0) {
      args.push(current.trim());
      current = '';
    } else current += token;
  }
  if (current.trim()) args.push(current.trim());
  return args;
}

/** The index after the parenthesis that closes the one just before `begin`, or the end of the source. */
function endOfArguments(source, begin) {
  let depth = 1;
  for (const { 0: token, index } of source.slice(begin).matchAll(TOKENS)) {
    if (token === '(') depth++;
    else if (token === ')') depth--;
    if (depth === 0) return begin + index + 1;
  }
  return source.length;
}

function literal(expr) {
  const parts = [...expr.matchAll(/"((?:[^"\\]|\\.)*)"/g)];
  if (parts.length === 0) return undefined;
  return parts.map((m) => JSON.parse(`"${m[1]}"`)).join('');
}

/**
 * String constants (`const string RuleId = "csharp/x";`), by `Class.Name` and by name, so ids held in constants
 * resolve. Several classes may hold a constant of the same name (each analyzer's `HardcodedCredentialRuleId`), so
 * `Class.Name` is looked up first.
 */
export function parseConstants(source) {
  const map = new Map();
  for (const m of source.matchAll(/const\s+string\s+(\w+)\s*=\s*("(?:[^"\\]|\\.)*")\s*;/g)) {
    const value = JSON.parse(m[2]);
    const owner = [...source.slice(0, m.index).matchAll(/\b(?:class|record|struct|interface)\s+(\w+)/g)].pop()?.[1];
    if (owner) map.set(`${owner}.${m[1]}`, value);
    map.set(m[1], value);
  }
  return map;
}

/** The value of a constant written as `Name` or `Class.Name` (or `Namespace.Class.Name`). */
function constantValue(constants, expression) {
  const parts = expression.split('.');
  return (parts.length > 1 ? constants.get(parts.slice(-2).join('.')) : undefined) ?? constants.get(parts.pop());
}

export function parseRules(source, constants = new Map()) {
  const rules = [];
  let from = 0;
  for (;;) {
    const start = source.indexOf('[LydiusRule(', from);
    if (start < 0) break;
    const begin = start + '[LydiusRule('.length;
    from = endOfArguments(source, begin);
    const args = splitArgs(source.slice(begin, from - 1));
    const named = Object.fromEntries(
      args.filter((a) => /^\w+\s*=/.test(a)).map((a) => [a.split('=')[0].trim(), literal(a)]),
    );
    const positional = args.filter((a) => !/^\w+\s*=/.test(a));
    const [id, kind, name, severity, description] = positional;
    const ruleId = literal(id ?? '') ?? constantValue(constants, (id ?? '').trim());
    if (!ruleId) continue; // an id held in a constant: skipped rather than guessed
    rules.push({
      id: ruleId,
      kind: kind.replace('FindingKind.', ''),
      name: literal(name),
      severity: severity.replace('Severity.', ''),
      description: literal(description),
      group: named.Group ?? null,
      helpUri: named.HelpUri ?? null,
    });
  }
  return rules;
}

export function readRules(srcDir) {
  const texts = [...csFiles(srcDir)].map((file) => readFileSync(file, 'utf8'));
  const constants = new Map();
  for (const text of texts) for (const [k, v] of parseConstants(text)) constants.set(k, v);
  const rules = [];
  for (const text of texts) if (text.includes('[LydiusRule(')) rules.push(...parseRules(text, constants));
  return rules.sort((a, b) => a.id.localeCompare(b.id));
}
