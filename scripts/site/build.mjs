// Builds the GitHub Pages site into <out> (default _site): copies site/, fills in the rule counts
// and writes the rules reference from the [LydiusRule] attributes (ADR 0055).
// Usage: node scripts/site/build.mjs [out]
import { cpSync, mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { readRules } from './rules.mjs';
import { renderIndex, renderRules } from './render.mjs';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '../..');
const out = resolve(process.argv[2] ?? join(root, '_site'));

const rules = readRules(join(root, 'src'));
if (rules.length === 0) throw new Error('No rules found; did the attribute move?');

rmSync(out, { recursive: true, force: true });
mkdirSync(out, { recursive: true });
cpSync(join(root, 'site'), out, { recursive: true });
writeFileSync(join(out, 'index.html'), renderIndex(readFileSync(join(root, 'site/index.html'), 'utf8'), rules));
writeFileSync(join(out, 'rules.html'), renderRules(rules));
writeFileSync(join(out, 'rules.json'), JSON.stringify(rules, null, 2));
writeFileSync(join(out, '.nojekyll'), '');
console.log(`Built ${out} with ${rules.length} rules`);
