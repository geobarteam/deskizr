// Show the declaration of each IDE1006 hit: which names, PascalCase or camelCase, static readonly or not, production or test.
import fs from 'node:fs';
import path from 'node:path';
const text = fs.readFileSync('.kit-test/build-all.log', 'utf8');
const re = /([A-Za-z]:\\[^\s(]+?\.cs)\((\d+),(\d+)\): warning IDE1006: Naming rule violation: Missing prefix: '(s_|_)'/g;
const seen = new Set();
const stats = {};
const samples = {};
let m;
while ((m = re.exec(text))) {
  const [, file, line, col, prefix] = m;
  const key = `${file}|${line}|${col}`;
  if (seen.has(key)) continue;
  seen.add(key);
  const rel = path.relative(process.cwd(), file).replace(/\\/g, '/');
  const src = fs.readFileSync(file, 'utf8').split(/\r?\n/)[Number(line) - 1];
  const name = src.slice(Number(col) - 1).match(/^\w+/)?.[0] ?? '?';
  const pascal = /^[A-Z]/.test(name);
  const where = rel.startsWith('src/Test/') ? 'test' : 'prod';
  const k = `${where} ${prefix} ${pascal ? 'PascalCase' : 'camelCase'}`;
  stats[k] = (stats[k] || 0) + 1;
  (samples[k] ??= []).length < 4 && samples[k].push(`${rel}:${line}  ${src.trim().slice(0, 110)}`);
}
for (const k of Object.keys(stats).sort()) {
  console.log(`${k}: ${stats[k]}`);
  for (const s of samples[k]) console.log('    ' + s);
}
