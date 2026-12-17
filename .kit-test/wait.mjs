// Wait until a gate's output file has as many PASS/FAIL step lines as asked, or a number of minutes passed; print the file.
import fs from 'node:fs';
const [file, steps, minutes] = [process.argv[2], Number(process.argv[3]), Number(process.argv[4])];
const until = Date.now() + minutes * 60000;
const count = () => (fs.existsSync(file) ? fs.readFileSync(file, 'utf8').match(/^(PASS|FAIL)\b/gm)?.length ?? 0 : 0);
const done = () => count() >= steps || (fs.existsSync(file) && /^FAIL\b/m.test(fs.readFileSync(file, 'utf8')));
while (!done() && Date.now() < until) await new Promise(r => setTimeout(r, 15000));
console.log(fs.existsSync(file) ? fs.readFileSync(file, 'utf8') : '(no output yet)');
