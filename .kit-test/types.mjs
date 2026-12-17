// C-1 scan: top-level types per .cs file under src/ (outside bin/obj), file named after its type; and namespace vs folder (C-3).
import fs from 'node:fs';
import path from 'node:path';
const root = path.join(process.cwd(), 'src');
const files = [];
(function walk(d) {
  for (const e of fs.readdirSync(d, { withFileTypes: true })) {
    if (e.isDirectory()) { if (!['bin', 'obj'].includes(e.name)) walk(path.join(d, e.name)); }
    else if (e.name.endsWith('.cs')) files.push(path.join(d, e.name));
  }
})(root);
function projectOf(file) {
  let d = path.dirname(file);
  while (d.startsWith(root)) {
    const p = fs.readdirSync(d).find(f => f.endsWith('.csproj'));
    if (p) {
      const xml = fs.readFileSync(path.join(d, p), 'utf8');
      const rn = (xml.match(/<RootNamespace>([^<]+)<\/RootNamespace>/) || [])[1] || p.replace('.csproj', '');
      return { dir: d, rootNs: rn, name: p.replace('.csproj', '') };
    }
    d = path.dirname(d);
  }
  return null;
}
const decl = /^(?:(?:public|internal|private|protected|file|static|sealed|abstract|partial|readonly|ref|unsafe|new)\s+)*(class|interface|record(?:\s+struct|\s+class)?|struct|enum|delegate)\s+(?:[\w<>\[\],.?\s]+?\s+)?([A-Za-z_]\w*)/;
const results = [];
const nsBad = [];
let prodFiles = 0, testFiles = 0;
for (const f of files) {
  const src = fs.readFileSync(f, 'utf8');
  const rel = path.relative(process.cwd(), f).replace(/\\/g, '/');
  const isTest = rel.startsWith('src/Test/');
  if (isTest) testFiles++; else prodFiles++;
  // strip block comments and strings roughly, keep lines
  const clean = src.replace(/\/\*[\s\S]*?\*\//g, m => m.replace(/[^\n]/g, ' ')).replace(/"""[\s\S]*?"""/g, m => m.replace(/[^\n]/g, ' '));
  const lines = clean.split(/\r?\n/);
  const fileScoped = /^namespace\s+[\w.]+\s*;/m.test(clean);
  const indent = fileScoped ? '' : '    ';
  const types = [];
  for (const line of lines) {
    if (!line.startsWith(indent) || /^\s/.test(line.slice(indent.length))) continue;
    if (line.trimStart().startsWith('//')) continue;
    const m = line.slice(indent.length).match(decl);
    if (m) {
      let kind = m[1].split(/\s+/)[0];
      let name = m[2];
      if (kind === 'delegate') {
        const dm = line.match(/delegate\s+[\w<>\[\],.?\s]+?\s+(\w+)\s*[<(]/);
        if (dm) name = dm[1];
      }
      types.push({ kind, name });
    }
  }
  const base = path.basename(f, '.cs').replace(/\.razor$/, '');
  const distinct = [...new Set(types.map(t => t.name))];
  results.push({ rel, isTest, n: types.length, distinct: distinct.length, types, base, lines: lines.length, named: distinct.length === 0 || (distinct.length === 1 && distinct[0] === base) });
  const ns = (clean.match(/^\s*namespace\s+([\w.]+)/m) || [])[1];
  const proj = projectOf(f);
  if (ns && proj) {
    const sub = path.relative(proj.dir, path.dirname(f)).split(path.sep).filter(Boolean).join('.');
    const expected = sub ? `${proj.rootNs}.${sub}` : proj.rootNs;
    if (ns !== expected) nsBad.push(`${rel}: namespace ${ns}, folder expects ${expected}`);
  }
}
const multi = results.filter(r => r.distinct > 1);
const misnamed = results.filter(r => r.distinct === 1 && !r.named);
console.log(`files: ${results.length} (production ${prodFiles}, test ${testFiles})`);
console.log(`more than one top-level type: ${multi.length} (production ${multi.filter(r => !r.isTest).length}, test ${multi.filter(r => r.isTest).length}); types in them: ${multi.reduce((a, r) => a + r.distinct, 0)}`);
console.log(`one type but file not named after it: ${misnamed.length}`);
for (const r of misnamed.slice(0, 15)) console.log(`   ${r.rel}: ${r.types[0].kind} ${r.types[0].name}`);
console.log('ten largest offenders (by number of types):');
for (const r of [...multi].sort((a, b) => b.distinct - a.distinct || b.lines - a.lines).slice(0, 10)) console.log(`   ${r.distinct} types, ${r.lines} lines  ${r.rel}`);
console.log('ten largest offenders (by lines):');
for (const r of [...multi].sort((a, b) => b.lines - a.lines).slice(0, 10)) console.log(`   ${r.lines} lines, ${r.distinct} types  ${r.rel}`);
const byProj = {};
for (const r of multi) { const k = r.rel.split('/').slice(1, 3).join('/'); byProj[k] = (byProj[k] || 0) + 1; }
console.log('offenders per folder:', JSON.stringify(byProj));
const kinds = {};
for (const r of multi) for (const t of r.types) kinds[t.kind] = (kinds[t.kind] || 0) + 1;
console.log('kinds in offending files:', JSON.stringify(kinds));
console.log(`files the split would create (types beyond the first): ${multi.reduce((a, r) => a + r.distinct - 1, 0)}`);
console.log(`namespace not matching folder: ${nsBad.length}`);
for (const x of nsBad.slice(0, 10)) console.log('   ' + x);
