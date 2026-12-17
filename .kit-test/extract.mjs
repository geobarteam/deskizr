// Extract a commit's tree into a folder using only `git show` (trees are listed by `git show <rev>:<dir>/`).
import { execFileSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
const [rev, out] = process.argv.slice(2);
function show(spec, binary) {
  return execFileSync('git', ['show', spec], { maxBuffer: 1 << 28, encoding: binary ? 'buffer' : 'utf8' });
}
let n = 0;
function walk(dir) {
  const listing = show(`${rev}:${dir}`).split('\n').slice(2).filter(Boolean);
  for (const entry of listing) {
    const rel = dir + entry;
    if (entry.endsWith('/')) walk(rel);
    else {
      const target = path.join(out, rel);
      fs.mkdirSync(path.dirname(target), { recursive: true });
      fs.writeFileSync(target, show(`${rev}:${rel}`, true));
      n++;
    }
  }
}
walk('');
console.log(`extracted ${n} files to ${out}`);
