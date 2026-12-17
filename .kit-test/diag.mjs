// Count unique build diagnostics per rule id (deduplicated by file+line+col+id), per project, with five examples each.
import fs from 'node:fs';
const text = fs.readFileSync(process.argv[2], 'utf8');
const re = /([A-Za-z]:\\[^\s(]+?\.(?:cs|razor|csproj|props|targets))\((\d+),(\d+)\): (warning|error) ([A-Z]+\d+): (.*?) \[([^\]]+)\]/g;
const seen = new Set();
const byId = new Map();
let m;
const root = process.cwd();
while ((m = re.exec(text))) {
  const [, file, line, col, sev, id, msg, proj] = m;
  const key = `${file}|${line}|${col}|${id}`;
  if (seen.has(key)) continue;
  seen.add(key);
  const rel = file.replace(root, '').replace(/\\/g, '/').replace(/^\//, '');
  const p = proj.split('\\').pop().replace('.csproj', '');
  if (!byId.has(id)) byId.set(id, { n: 0, sev, projects: {}, files: new Set(), examples: [], msgs: {} });
  const e = byId.get(id);
  e.n++;
  e.projects[p] = (e.projects[p] || 0) + 1;
  e.files.add(rel);
  const shortMsg = msg.replace(/\s*\(https?:[^)]*\)/, '').slice(0, 90);
  e.msgs[shortMsg] = (e.msgs[shortMsg] || 0) + 1;
  if (e.examples.length < 5) e.examples.push(`${rel}:${line}  ${shortMsg}`);
}
const rows = [...byId.entries()].sort((a, b) => b[1].n - a[1].n);
let total = 0;
for (const [id, e] of rows) {
  total += e.n;
  console.log(`\n${id} (${e.sev}) ${e.n} in ${e.files.size} files; ${JSON.stringify(e.projects)}`);
  const top = Object.entries(e.msgs).sort((a, b) => b[1] - a[1]).slice(0, 4);
  for (const [k, v] of top) console.log(`   msg x${v}: ${k}`);
  for (const x of e.examples) console.log(`   - ${x}`);
}
console.log(`\nTOTAL unique diagnostics: ${total}`);
