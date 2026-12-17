// Of the C-1 offenders, how many are exactly an interface I<X> and its class <X> (the kit's handler/query/view-model pattern before 3.32.0).
import fs from 'node:fs';
import path from 'node:path';
const files = [];
(function walk(d) {
  for (const e of fs.readdirSync(d, { withFileTypes: true })) {
    if (e.isDirectory()) { if (!['bin', 'obj'].includes(e.name)) walk(path.join(d, e.name)); }
    else if (e.name.endsWith('.cs') && !e.name.endsWith('.Designer.cs')) files.push(path.join(d, e.name));
  }
})('src');
const decl = /^(?:(?:public|internal|private|protected|file|static|sealed|abstract|partial|readonly|ref)\s+)*(class|interface|record|struct|enum|delegate)\s+(?:[\w<>\[\],.?]+\s+)?([A-Za-z_]\w*)/;
let pairs = 0, pairsWithMore = 0, other = 0;
const otherList = [];
for (const f of files) {
  const names = [...new Set(fs.readFileSync(f, 'utf8').split(/\r?\n/).map(l => l.match(decl)?.[2]).filter(Boolean))];
  if (names.length < 2) continue;
  const hasPair = names.some(n => names.includes('I' + n));
  if (names.length === 2 && hasPair) pairs++;
  else if (hasPair) pairsWithMore++;
  else { other++; otherList.push(`${names.length} ${f.replace(/\\/g, '/')}`); }
}
console.log({ interfaceAndClassOnly: pairs, interfaceAndClassPlusMore: pairsWithMore, otherGroupings: other });
