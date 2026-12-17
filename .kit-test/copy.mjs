// Copy the solution (root build files and src/ without bin and obj) into .kit-test/copy, to try dotnet format there.
import fs from 'node:fs';
import path from 'node:path';
const d = '.kit-test/copy';
fs.rmSync(d, { recursive: true, force: true });
for (const f of ['Deskizr.slnx', 'Directory.Build.props', 'Directory.Packages.props', 'global.json', '.editorconfig']) {
  if (fs.existsSync(f)) fs.cpSync(f, path.join(d, f));
}
fs.cpSync('src', path.join(d, 'src'), { recursive: true, filter: s => !['bin', 'obj'].includes(path.basename(s)) });
console.log('copied');
